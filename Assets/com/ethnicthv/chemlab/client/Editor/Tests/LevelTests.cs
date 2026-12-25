using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.client.core.game.hand;
using com.ethnicthv.chemlab.client.editor;
using com.ethnicthv.chemlab.client.game;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace com.ethnicthv.chemlab.client.tests
{
    /// <summary>
    /// Volumes are read at the marks on the glass.
    /// </summary>
    public class LevelTests
    {
        private readonly List<GameObject> _objects = new();

        private static IEnumerable<string> Marked => LabToolBuilder.Scales.Keys;

        [TearDown]
        public void TearDown()
        {
            _objects.ForEach(Object.DestroyImmediate);
            _objects.Clear();
        }

        private Vessel Create(string name)
        {
            //Note: a liquid has a material of its own, which Unity does not like outside of the play mode
            LogAssert.ignoreFailingMessages = true;
            var tool = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(LabToolBuilder.ToolFolder + name + ".prefab"));
            tool.transform.SetPositionAndRotation(new Vector3(700, 3, 700), Quaternion.Euler(0, 35, 0));
            _objects.Add(tool);
            Physics.SyncTransforms();
            return tool.GetComponentInChildren<Vessel>();
        }

        [TestCaseSource(nameof(Marked))]
        public void Number_IsWhereThatMuchLiquidEnds(string name)
        {
            var vessel = Create(name);
            var liters = vessel.GetComponent<BottleBehaviour>().GetMaxVolume();
            var numbers = vessel.GetComponentsInChildren<TMP_Text>().Where(text => text.name.StartsWith("Mark ")).ToList();
            Assert.IsNotEmpty(numbers);
            foreach (var number in numbers)
            {
                var part = float.Parse(number.text) / 1000 / liters;
                Assert.That(part, Is.InRange(0, 1), number.text);
                Assert.AreEqual(Vessel.FindLevel(vessel.Shape, part), number.transform.localPosition.y, 0.002f, number.text);
            }
        }

        [Test]
        public void Mark_OfTheVolumetricFlask_IsInItsNeck()
        {
            var shape = Create("Volumetric Flask").Shape;
            var level = Vessel.FindLevel(shape, 1.5f / 1.6f);
            var widest = Enumerable.Range(0, 50).Max(i => shape.GetSmallestRadius(Mathf.Lerp(shape.Bottom, shape.Top, i / 50f)));
            Assert.Less(shape.GetSmallestRadius(level), 0.35f * widest);
            Assert.Less(level, shape.Top - 0.2f);
        }

        [TestCaseSource(nameof(Marked))]
        public void Marks_AreNotUnderTheName(string name)
        {
            var vessel = Create(name);
            var label = vessel.GetComponentsInChildren<Transform>(true).First(part => part.name == "Label");
            Assert.Greater(Vector3.Angle(vessel.Marks.forward, Vector3.ProjectOnPlane(-label.forward, Vector3.up)), 60);
        }

        [TestCaseSource(nameof(Marked))]
        public void Eyes_AreAsHighAsTheLiquidInFrontOfTheMarks(string name)
        {
            var vessel = Create(name);
            var bottle = vessel.GetComponent<BottleBehaviour>();
            vessel.ShowLiquid(0.6f, Color.blue);
            Assert.AreSame(vessel, LevelView.FindMarked(bottle.gameObject));

            var front = LevelView.FindFront(vessel, new Vector3(700, 14, 680));
            Assert.Less(Vector3.Angle(front, Vector3.back), 0.1f, "not from the side of the player");
            var eyes = LevelView.Find(vessel, front);
            Assert.AreEqual(3 + Vessel.FindLevel(vessel.Shape, 0.6f), eyes.position.y, 0.001f);
            Assert.AreEqual(0, eyes.forward.y, 0.001f);
            Assert.Less(Vector3.Angle(eyes.forward, Vector3.forward), 0.1f);
            var sideways = Vector3.Cross(eyes.forward, vessel.transform.position - eyes.position);
            Assert.AreEqual(0, sideways.y, 0.01f, "does not look at the middle");
        }

        [Test]
        public void Eyes_StayInFrontOfWhatIsInTheWay()
        {
            var vessel = Create("Beaker");
            vessel.ShowLiquid(0.5f, Color.blue);
            var free = LevelView.Find(vessel, Vector3.back).position;
            var box = new GameObject("Box").AddComponent<BoxCollider>();
            _objects.Add(box.gameObject);
            box.size = new Vector3(4, 4, 0.2f);
            box.transform.position = free;
            Physics.SyncTransforms();
            Assert.Less(Vector3.Distance(LevelView.Find(vessel, Vector3.back).position, vessel.Surface), Vector3.Distance(free, vessel.Surface) - 0.3f);
        }

        [TestCaseSource(nameof(Marked))]
        public void Vessel_TurnsItsMarksToThePlayer(string name)
        {
            var vessel = Create(name);
            var place = vessel.transform.position;
            var turn = new MarkTurn();
            Assert.IsTrue(turn.Begin(vessel, Vector3.left));
            var last = Vector3.Angle(vessel.Marks.forward, Vector3.left);
            for (var i = 0; i < 100 && turn.IsTurning; i++)
            {
                turn.Update(0.02f);
                var angle = Vector3.Angle(vessel.Marks.forward, Vector3.left);
                Assert.LessOrEqual(angle, last + 0.01f);
                Assert.Less(last - angle, 15, "it jumps");
                last = angle;
            }

            Assert.IsFalse(turn.IsTurning);
            Assert.Less(last, 0.1f);
            Assert.Less(Vector3.Distance(place, vessel.transform.position), 0.001f);
            Assert.Less(Vector3.Angle(vessel.transform.up, Vector3.up), 0.1f);
            Assert.IsFalse(turn.Begin(vessel, Vector3.left), "it is turned again");
        }

        [Test]
        public void Buret_IsReadFromTheSideOfItsMarks()
        {
            var vessel = Create("Titration Stand");
            var before = vessel.transform.rotation;
            var front = LevelView.FindFront(vessel, new Vector3(700, 14, 720));
            Assert.Less(Vector3.Angle(front, vessel.Marks.forward), 0.1f);
            Assert.IsFalse(new MarkTurn().Begin(vessel, Vector3.left));
            Assert.AreEqual(before, vessel.transform.rotation);
        }

        [Test]
        public void Surface_IsTheUppermostLiquid()
        {
            var vessel = Create("Beaker");
            var empty = vessel.Surface;
            vessel.ShowLiquids(0.8f, Color.blue, 0.4f, Color.cyan, 0.35f, Color.red);
            Assert.AreEqual(3 + Vessel.FindLevel(vessel.Shape, 0.8f), vessel.Surface.y, 0.001f);
            vessel.ShowLiquid(0.7f, Color.clear, 0.2f, Color.white);
            Assert.AreEqual(3 + Vessel.FindLevel(vessel.Shape, 0.7f), vessel.Surface.y, 0.001f);
            vessel.HideLiquid();
            Assert.AreEqual(empty, vessel.Surface);
        }

        [Test]
        public void VesselWithoutMarks_HasNoLevelToRead()
        {
            Assert.IsNull(LevelView.FindMarked(Create("Round Bottom Flask").gameObject));
            Assert.IsNull(LevelView.FindMarked(null));
        }
    }
}
