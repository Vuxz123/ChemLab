using System.Linq;
using System.Reflection;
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
        private const BindingFlags Hidden = BindingFlags.NonPublic | BindingFlags.Instance;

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
        public void Vessel_TellsNothingAboutWhatIsInIt()
        {
            var beaker = Create("Beaker");
            Assert.AreEqual(new[] { "Beaker" }, Read(Part(beaker)));
            var bottle = beaker.GetComponentInChildren<BottleBehaviour>();
            Fill(bottle, 0.12f);
            Assert.AreEqual(new[] { "Beaker" }, Read(Part(beaker)));
            Assert.IsNull(ToolDescription.DescribeHeld(beaker.transform));
            CollectionAssert.DoesNotContain(bottle.GetOptions().Select(option => option.name), "View content");
        }

        [Test]
        public void Solids_AreSeenButNotNamedOrMeasured([Values("Crucible", "Crucible Tongs")] string name)
        {
            var tool = Create(name);
            Assert.AreEqual(new[] { name, "empty" }, Read(Part(tool)));
            var content = name == "Crucible" ? tool.GetComponentInChildren<Crucible>().Content : tool.GetComponentInChildren<Tongs>().Content;
            content.Sample.Add(Molecules.CalciumCarbonate, 0.02f, 0);
            Assert.AreEqual(new[] { name, "a solid" }, Read(Part(tool)));
        }

        [Test]
        public void Filter_ShowsTheSolidButDoesNotNameIt()
        {
            var stand = Create("Filter Stand");
            var mixture = Mixture.Pure(Molecules.Water);
            mixture.AddMoles(Molecules.CalciumCarbonate, 0.5f, out _);
            stand.GetComponentInChildren<BottleBehaviour>().SetMixtureAndVolume(mixture, 0.1f);
            Assert.AreEqual(new[] { "Filter Stand", "solid on the paper, nothing below" }, Read(Part(stand)));
        }

        [Test]
        public void SeparatoryFunnel_ShowsItsLayersWithoutVolumes()
        {
            var stand = Create("Separation Stand");
            Fill(stand.GetComponentInChildren<BottleBehaviour>(), 0.1f);
            Assert.AreEqual(new[] { "Separation Stand", "one layer, nothing below" }, Read(Part(stand)));
        }

        [Test]
        public void FlameWire_DoesNotNameTheSalt()
        {
            var wire = Create("Flame Test Wire");
            Assert.AreEqual(new[] { "Flame Test Wire", "clean" }, Read(Part(wire)));
            typeof(FlameWire).GetField("_rest", Hidden)
                .SetValue(wire.GetComponentInChildren<FlameWire>(), 1);
            Assert.AreEqual(new[] { "Flame Test Wire", "with a sample" }, Read(Part(wire)));
        }

        [Test, SetCulture("vi-VN")]
        public void SmallVolumes_HaveOneDecimalAndAPoint()
        {
            var tube = Create("Pipet");
            Fill(tube.GetComponentInChildren<Pipet>().Content, 0.0025f);
            StringAssert.StartsWith("2.5 / ", Read(Part(tube))[1]);
        }

        [Test]
        public void Vessel_OnAPlateTellsWhetherItIsOn()
        {
            var (plate, beaker) = (Create("Hot Plate"), Create("Beaker"));
            Assert.AreEqual(new[] { "Hot Plate", "off, set to 150 °C" }, Read(Part(plate)));
            plate.GetComponentInChildren<ToolSlot>().Put(beaker.transform);
            Assert.AreEqual("Hot Plate: off, set to 150 °C", Read(Part(beaker))[1]);
            plate.GetComponentInChildren<HeaterBehaviour>().Operate(1);
            Assert.AreEqual("Hot Plate: off, set to 200 °C", Read(Part(beaker))[1]);
        }

        [Test]
        public void Stand_ReadsItsScaleOnce()
        {
            var (stand, flask) = (Create("Titration Stand"), Create("Erlenmeyer Flask"));
            stand.GetComponentInChildren<ToolSlot>().Put(flask.transform);
            Assert.AreEqual(new[] { "Titration Stand", "the buret is empty" }, Read(Part(stand)));
            Assert.AreEqual("Titration Stand: the buret is empty", Read(Part(flask))[1]);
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
            Assert.AreEqual(new[] { "Filtering Flask", "gas goes to Beaker" }, Read(Part(flask)));
            Object.DestroyImmediate(beaker);
            Assert.AreEqual(new[] { "Filtering Flask" }, Read(Part(flask)));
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
        public void ClosedVessel_DoesNotTellItsPressure()
        {
            var bottle = Create("Erlenmeyer Flask").GetComponentInChildren<BottleBehaviour>();
            //Note: nothing does that outside of the play mode
            typeof(BottleBehaviour).GetMethod("Awake", Hidden)!.Invoke(bottle, null);
            Fill(bottle, 0.1f);
            bottle.GetOptions().First(option => option.name == "Put a stopper on").onClick();
            CollectionAssert.Contains(bottle.GetOptions().Select(option => option.name), "Take the stopper off");
        }

        [Test]
        public void HeatedVessel_DoesNotTellItsTemperature()
        {
            var (tube, burner) = (Create("Test Tube"), Create("Bunsen Burner"));
            Fill(tube.GetComponentInChildren<BottleBehaviour>(), 0.005f);
            Assert.AreEqual("Heating", tube.GetComponentInChildren<PouringTool>().Use(Part(burner), 0.1f, 0));
        }

        [Test]
        public void VesselUnderTheTap_TellsWhatRanInButNotHowMuchIsInIt()
        {
            var sink = CreateDevice<Sink>();
            typeof(Sink).GetProperty(nameof(Sink.IsOpen))!.SetValue(sink, true);
            var beaker = Create("Beaker");
            Fill(beaker.GetComponentInChildren<BottleBehaviour>(), 0.5f);
            StringAssert.StartsWith("Filled in ", beaker.GetComponentInChildren<PouringTool>().Use(sink.gameObject, 0.1f, 0));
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
            StringAssert.IsMatch(@"^Electronic Scale: \d+\.\d\d g$", Read(Part(beaker))[1]);
        }
    }
}
