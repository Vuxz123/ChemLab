using System.Linq;
using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.core.game.hand;
using com.ethnicthv.chemlab.client.editor;
using com.ethnicthv.chemlab.client.game;
using com.ethnicthv.chemlab.client.game.device;
using com.ethnicthv.chemlab.client.game.tool;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.tests
{
    public class ToolDescriptionTests
    {
        private readonly System.Collections.Generic.List<GameObject> _things = new();

        [TearDown]
        public void TearDown()
        {
            foreach (var thing in _things.Where(thing => thing != null)) Object.DestroyImmediate(thing);
            _things.Clear();
        }

        private GameObject Create(string name)
        {
            var thing = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(LabToolBuilder.ToolFolder + name + ".prefab"));
            thing.name = name;
            _things.Add(thing);
            return thing;
        }

        private T CreateDevice<T>() where T : Component
        {
            var room = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/com/ethnicthv/assets/game/room/Lab Room.prefab"));
            _things.Add(room);
            return room.GetComponentInChildren<T>();
        }

        private static GameObject Part(GameObject tool) => tool.transform.GetChild(0).gameObject;

        private static void Fill(IMixtureContainer container, float liters)
        {
            container.AddMixture(Mixture.Pure(Molecules.Water), liters);
        }

        private static string[] Read(GameObject target) => ToolDescription.Get(target).Split('\n');

        [Test]
        public void Vessel_TellsHowFullItIs()
        {
            var beaker = Create("Beaker");
            var bottle = beaker.GetComponentInChildren<BottleBehaviour>();
            var most = 1000 * bottle.GetMaxVolume();
            Assert.AreEqual(new[] { "Beaker", FormattableString($"empty, {most:0} mL") }, Read(Part(beaker)));
            Fill(bottle, 0.12f);
            Assert.AreEqual(new[] { "Beaker", FormattableString($"120 / {most:0} mL") }, Read(Part(beaker)));
        }

        [Test, SetCulture("vi-VN")]
        public void SmallVolumes_HaveOneDecimalAndAPoint()
        {
            var tube = Create("Test Tube");
            Fill(tube.GetComponentInChildren<BottleBehaviour>(), 0.0025f);
            StringAssert.StartsWith("2.5 / ", Read(Part(tube))[1]);
        }

        [Test]
        public void Vessel_OnAPlateTellsWhetherItIsOn()
        {
            var (plate, beaker) = (Create("Hot Plate"), Create("Beaker"));
            Assert.AreEqual(new[] { "Hot Plate", "off, set to 150 °C" }, Read(Part(plate)));
            plate.GetComponentInChildren<ToolSlot>().Put(beaker.transform);
            Assert.AreEqual("Hot Plate: off, set to 150 °C", Read(Part(beaker))[2]);
            plate.GetComponentInChildren<HeaterBehaviour>().Operate(1);
            Assert.AreEqual("Hot Plate: off, set to 200 °C", Read(Part(beaker))[2]);
        }

        [Test]
        public void Stand_ReadsItsScaleOnce()
        {
            var (stand, flask) = (Create("Titration Stand"), Create("Erlenmeyer Flask"));
            stand.GetComponentInChildren<ToolSlot>().Put(flask.transform);
            Assert.AreEqual(new[] { "Titration Stand", "the buret is empty" }, Read(Part(stand)));
            Assert.AreEqual("Titration Stand: the buret is empty", Read(Part(flask))[2]);
        }

        [Test]
        public void Pipet_TellsItsVolumeButNotTheSubstance()
        {
            var tool = Create("Pipet");
            var pipet = tool.GetComponentInChildren<Pipet>();
            Assert.AreEqual(new[] { "Pipet", "empty, set to 10 mL" }, Read(Part(tool)));
            Fill(pipet.Content, 0.003f);
            Assert.AreEqual(new[] { "Pipet", "3 / 10 mL" }, Read(Part(tool)));
            Assert.AreEqual("Pipet: 3 / 10 mL", ToolDescription.DescribeHeld(tool.transform));
        }

        [Test]
        public void Vessel_TellsWhereItsGasGoes()
        {
            var (flask, beaker) = (Create("Filtering Flask"), Create("Beaker"));
            var lead = flask.GetComponentInChildren<BottleBehaviour>().GetDropOptions(Part(beaker)).First(option => option.name == "Lead gas into");
            lead.onClick();
            StringAssert.EndsWith(" mL, gas goes to Beaker", Read(Part(flask))[1]);
            Object.DestroyImmediate(beaker);
            StringAssert.EndsWith(" mL", Read(Part(flask))[1]);
        }

        [Test]
        public void Spoon_TellsItsMassButNotTheSubstance()
        {
            var tool = Create("Spoon");
            Assert.AreEqual(new[] { "Spoon", "empty" }, Read(Part(tool)));
            tool.GetComponentInChildren<Spoon>().Portion.AddGrams(Molecules.Water, 2.34f);
            Assert.AreEqual(new[] { "Spoon", "2.3 g" }, Read(Part(tool)));
        }

        [Test]
        public void HeldTool_WithoutAStateIsNotDescribed()
        {
            Assert.IsNull(ToolDescription.DescribeHeld(Create("Litmus Paper").transform));
            Assert.IsNull(ToolDescription.DescribeHeld(null));
        }

        [Test]
        public void Devices_OfTheRoomHaveANameAndAState()
        {
            var scale = CreateDevice<ElectronicScale>();
            Assert.AreEqual(new[] { "Electronic Scale", "0.00 g" }, Read(scale.gameObject));
            var room = scale.transform.root;
            Assert.AreEqual(new[] { "Centrifuge", "ready" }, Read(room.GetComponentInChildren<Centrifuge>().gameObject));
            Assert.AreEqual(new[] { "Microscope", "nothing on the stage" }, Read(room.GetComponentInChildren<Microscope>().gameObject));
            Assert.IsNull(ToolDescription.Get(room.gameObject), "only furniture");

            var beaker = Create("Beaker");
            scale.GetComponentInChildren<ToolSlot>().Put(beaker.transform);
            StringAssert.IsMatch(@"^Electronic Scale: \d+\.\d\d g$", Read(Part(beaker))[2]);
        }

        private static string FormattableString(System.FormattableString text) => System.FormattableString.Invariant(text);
    }
}
