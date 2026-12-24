using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.client.core.game;
using com.ethnicthv.chemlab.client.core.game.hand;
using com.ethnicthv.chemlab.client.game.effect;
using NUnit.Framework;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.tests
{
    public class FeelTests
    {
        private const float Frame = 1 / 60f;

        private readonly List<Object> _objects = new();

        [TearDown]
        public void TearDown()
        {
            _objects.ForEach(Object.DestroyImmediate);
            _objects.Clear();
        }

        private Transform Create(string name, Transform parent = null)
        {
            var item = new GameObject(name);
            item.transform.SetParent(parent, false);
            if (parent == null) _objects.Add(item);
            return item.transform;
        }

        [Test]
        public void Gait_ReachesTheSpeedSoonAndStops()
        {
            var gait = new Gait();
            var goal = Vector3.forward * 28;
            gait.Accelerate(goal, Frame);
            Assert.That(gait.Velocity.magnitude, Is.InRange(1, 14));
            for (var i = 0; i < 24; i++) gait.Accelerate(goal, Frame);
            Assert.Greater(gait.Velocity.magnitude, 27);
            for (var i = 0; i < 30; i++) gait.Accelerate(Vector3.zero, Frame);
            Assert.AreEqual(Vector3.zero, gait.Velocity);
        }

        [TestCase(30)]
        [TestCase(144)]
        public void Gait_MakesTheSameStepsAtEveryFrameRate(int framesPerSecond)
        {
            var gait = new Gait();
            var steps = 0;
            for (var i = 0; i < 4 * framesPerSecond; i++) steps += gait.Move(28, 1f / framesPerSecond) ? 1 : 0;
            Assert.AreEqual(4 * 28 / Gait.StepLength, steps, 1);
        }

        [Test]
        public void Gait_HoldsTheHeadStillAfterStopping()
        {
            var gait = new Gait();
            var highest = 0f;
            for (var i = 0; i < 120; i++)
            {
                gait.Move(28, Frame);
                highest = Mathf.Max(highest, gait.Bob.magnitude);
            }

            Assert.That(highest, Is.InRange(0.05f, 0.5f));
            for (var i = 0; i < 240; i++) Assert.IsFalse(gait.Move(0, Frame));
            Assert.AreEqual(0, gait.Bob.magnitude, 1e-5f);
        }

        [Test]
        public void PutMotion_EndsExactlyAtThePlace()
        {
            var drawer = Create("Drawer");
            drawer.position = new Vector3(3, 1, 2);
            var tool = Create("Tool", drawer);
            tool.localPosition = new Vector3(1, 0, 1);
            var motion = new PutMotion();
            motion.Begin(tool, new Pose(new Vector3(0, 9, 0), Quaternion.Euler(0, 80, 0)));
            Assert.AreEqual(9, tool.position.y, 1e-4f);

            Assert.IsNull(motion.Update(PutMotion.Duration / 2));
            Assert.That(tool.position.y, Is.InRange(1, 5));
            //Note: the drawer closes meanwhile
            drawer.position = new Vector3(3, 1, 8);
            Assert.AreEqual(tool, motion.Update(PutMotion.Duration));
            Assert.AreEqual(new Vector3(1, 0, 1), tool.localPosition);
            Assert.AreEqual(Quaternion.identity, tool.localRotation);
            Assert.IsNull(motion.Update(1));
        }

        [Test]
        public void PutMotion_LeavesAToolThatWasTakenAway()
        {
            var tool = Create("Tool", Create("Slot"));
            var motion = new PutMotion();
            motion.Begin(tool, new Pose(Vector3.up, Quaternion.identity));
            tool.SetParent(null);
            _objects.Add(tool.gameObject);
            tool.position = Vector3.one * 7;
            Assert.IsNull(motion.Update(1));
            Assert.AreEqual(Vector3.one * 7, tool.position);
        }

        [Test]
        public void OutlineMesh_HasNoSplitCorners()
        {
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _objects.Add(cube);
            var mesh = cube.GetComponent<MeshFilter>().sharedMesh;
            Assert.AreEqual(24, mesh.vertexCount);
            var outline = OutlineMesh.Create(mesh);
            _objects.Add(outline);
            Assert.AreEqual(8, outline.vertexCount);
            Assert.AreEqual(36, outline.triangles.Length);
            for (var i = 0; i < 8; i++) Assert.Greater(Vector3.Dot(outline.normals[i], outline.vertices[i].normalized), 0.8f);
        }

        [Test]
        public void Highlight_LeavesOutTextsAndLiquids()
        {
            var jar = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/com/ethnicthv/assets/game/room/Substance Jar.prefab");
            var shapes = jar.GetComponentsInChildren<MeshRenderer>(true).Where(renderer => Highlight.IsShape(renderer, out _))
                .Select(renderer => renderer.name).ToList();
            Assert.GreaterOrEqual(shapes.Count, 2);
            Assert.That(shapes, Has.None.EqualTo("Liquid").And.None.EqualTo("Text"));
        }

        [Test]
        public void Effects_HaveTheHighlightAndTheNewSounds()
        {
            var assets = EffectAssets.Instance;
            Assert.IsNotNull(assets.highlightMask);
            Assert.IsNotNull(assets.highlightOutline);
            Assert.IsNotNull(assets.step);
            Assert.IsNotNull(assets.chime);
        }
    }
}
