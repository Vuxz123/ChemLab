using System.Linq;
using System.Reflection;
using com.ethnicthv.chemlab.client.core.game.hand;
using com.ethnicthv.chemlab.client.editor;
using com.ethnicthv.chemlab.client.game;
using com.ethnicthv.chemlab.client.game.device;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.tests
{
    public class SeparationTests
    {
        private const float SecondsToSeparate = 6;

        private GameObject _stand;
        private GameObject _beaker;

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_stand);
            Object.DestroyImmediate(_beaker);
        }

        private static GameObject Create(string name)
        {
            return Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(LabToolBuilder.ToolFolder + name + ".prefab"));
        }

        /// <returns> Water below the same volume of toluene, at rest </returns>
        private static BottleBehaviour FillWithLayers(GameObject tool, float volume)
        {
            var bottle = tool.GetComponentInChildren<BottleBehaviour>();
            var mixture = Mixture.CreateMixture();
            mixture.AddMoles(Molecules.Water, Molecules.Water.GetPureConcentration() / 2, out _);
            mixture.AddMoles(Molecules.Toluene, Molecules.Toluene.GetPureConcentration() / 2, out _);
            bottle.SetMixtureAndVolume(mixture, volume);
            Wait(bottle, SecondsToSeparate);
            return bottle;
        }

        //Note: the bottle itself does it only while the game runs
        private static void Wait(BottleBehaviour bottle, float seconds)
        {
            var field = typeof(BottleBehaviour).GetField("_layers", BindingFlags.Instance | BindingFlags.NonPublic);
            ((LayerSeparation)field!.GetValue(bottle)).Update(bottle.GetMixture(), bottle.GetVolume(), seconds, false);
        }

        [Test]
        public void Layers_AppearAfterAWhile()
        {
            _beaker = Create("Beaker");
            var bottle = FillWithLayers(_beaker, 0.2f);
            Assert.IsNotNull(bottle.Layers);
            bottle.SetMixtureAndVolume(bottle.GetMixture().Copy(), 0.2f);
            Wait(bottle, 1);
            Assert.IsNull(bottle.Layers, "it was just mixed");
        }

        [Test]
        public void Beaker_LetsTheUpperLayerOutFirst()
        {
            _beaker = Create("Beaker");
            _stand = Create("Erlenmeyer Flask");
            var bottle = FillWithLayers(_beaker, 0.2f);
            var other = _stand.GetComponentInChildren<BottleBehaviour>();
            Pouring.Pour(bottle, other, 0.05f);
            Assert.Greater(other.GetMixture().GetMoles(Molecules.Toluene), 9);
            Assert.AreEqual(0.15f, bottle.GetVolume(), 0.001f);
            Assert.AreEqual(0.05f, bottle.Layers.UpperVolume, 0.002f);
            Assert.AreEqual(0.1f, bottle.Layers.LowerVolume, 0.002f);
        }

        [Test]
        public void Funnel_LetsTheLowerLayerOutFirst()
        {
            _beaker = Create("Beaker");
            _stand = Create("Separation Stand");
            var funnel = FillWithLayers(_stand, 0.2f);
            _stand.GetComponentInChildren<ToolSlot>().Put(_beaker.transform);
            var beaker = _beaker.GetComponentInChildren<BottleBehaviour>();
            StringAssert.Contains("two layers", _stand.GetComponentInChildren<SeparatoryFunnel>().GetReading());
            Assert.AreEqual(0.1f, funnel.GetPourableVolume(), 0.002f);
            Pouring.Pour(funnel, beaker, 1);
            Assert.Greater(beaker.GetMixture().GetMoles(Molecules.Water), 54);
            Assert.Greater(funnel.GetMixture().GetMoles(Molecules.Toluene), 9);
            Assert.AreEqual(0.1f, funnel.GetVolume(), 0.002f);
        }

        [Test]
        public void Funnel_HasATapThatNeedsAFlask()
        {
            _stand = Create("Separation Stand");
            FillWithLayers(_stand, 0.2f);
            var funnel = _stand.GetComponentInChildren<SeparatoryFunnel>();
            Assert.IsNull(funnel.GetOperation());
            _beaker = Create("Beaker");
            _stand.GetComponentInChildren<ToolSlot>().Put(_beaker.transform);
            funnel.Operate();
            Assert.IsTrue(funnel.IsOpen);
        }

        [Test]
        public void SettledSolid_StaysOnThePaper()
        {
            _stand = Create("Filter Stand");
            _beaker = Create("Beaker");
            var paper = _stand.GetComponentInChildren<BottleBehaviour>();
            var mixture = Mixture.Pure(Molecules.Water);
            mixture.AddMoles(Molecules.CalciumCarbonate, 0.5f, out _);
            paper.SetMixtureAndVolume(mixture, 0.1f);
            paper.Settle();
            var beaker = _beaker.GetComponentInChildren<BottleBehaviour>();
            Pouring.Pour(paper, beaker, 1);
            Assert.IsFalse(beaker.GetMixture().HasSolids());
            Assert.Greater(beaker.GetVolume(), 0.095f);
            Assert.AreEqual(0.05f, paper.GetVolume() * paper.GetMixture().GetMoles(Molecules.CalciumCarbonate), 1E-4f);
            Assert.AreEqual(Molecules.CalciumCarbonate, paper.FindSolid());
        }

        [TestCase("Separation Stand", 0.25f)]
        [TestCase("Filter Stand", 0.1f)]
        public void Funnels_HoldEnough(string name, float liters)
        {
            _stand = Create(name);
            Assert.AreEqual(1, _stand.GetComponentsInChildren<BottleBehaviour>().Length);
            Assert.GreaterOrEqual(_stand.GetComponentInChildren<BottleBehaviour>().GetMaxVolume(), liters);
            var vessel = _stand.GetComponentInChildren<Vessel>();
            var plate = _stand.GetComponentInChildren<ToolSlot>().transform.position;
            Assert.Greater(vessel.Shape.Bottom, plate.y + 2.5f, "a flask fits below");
        }

        [Test]
        public void Thermometer_ShowsWhereTheVaporCondenses()
        {
            var steam = Mixture.Pure(Molecules.Water);
            steam.SetTemperature(375.5f);
            Assert.AreEqual(373.15f, Condenser.FindVaporTemperature(steam), 0.5f, "salt water boils hotter than its steam condenses");
        }

        [Test]
        public void Condenser_TakesTheTubeOfAFlask()
        {
            _stand = Create("Condenser Stand");
            _beaker = Create("Florence Flask");
            var flask = _beaker.GetComponentInChildren<BottleBehaviour>();
            var names = flask.GetDropOptions(_stand.transform.GetChild(0).gameObject).Select(option => option.name);
            CollectionAssert.AreEqual(new[] { "Lead gas into" }, names);
            var condenser = _stand.GetComponentInChildren<Condenser>();
            Assert.Greater(condenser.GasMouth.y, condenser.GasEnd.y);
            StringAssert.Contains("nothing below", condenser.GetReading());
            var beaker = Create("Beaker");
            _stand.GetComponentInChildren<ToolSlot>().Put(beaker.transform);
            var reading = condenser.GetReading();
            Object.DestroyImmediate(beaker);
            Assert.AreEqual("no vapor", reading);
        }
    }
}
