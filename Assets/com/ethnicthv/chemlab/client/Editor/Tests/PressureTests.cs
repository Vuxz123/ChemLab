using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.editor;
using com.ethnicthv.chemlab.client.game;
using com.ethnicthv.chemlab.client.game.effect;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;
using com.ethnicthv.chemlab.engine.reaction;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.tests
{
    /// <summary> Gas that cannot get out fast enough, and solids in vessels without a liquid </summary>
    public class PressureTests
    {
        private const BindingFlags Hidden = BindingFlags.NonPublic | BindingFlags.Instance;
        private const double Room = 298.15;

        // In liters, at room temperature
        private const float MolarVolume = 24.47f;

        private GameObject _object;

        [OneTimeSetUp]
        public void RegisterReactions()
        {
            Assert.IsNotNull(StaticReactions.SodiumDissolution);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_object);
        }

        private BottleBehaviour Create(string tool)
        {
            _object = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(LabToolBuilder.ToolFolder + tool + ".prefab"));
            var bottle = _object.GetComponentInChildren<BottleBehaviour>();
            //Note: nothing does that outside of the play mode
            typeof(BottleBehaviour).GetMethod("Awake", Hidden)!.Invoke(bottle, null);
            typeof(BottleBehaviour).GetField("_environmentTemperature", Hidden)!.SetValue(bottle, 298f);
            return bottle;
        }

        //Note: a whole tick needs the colors of the scene for the solids
        private static void Step(BottleBehaviour bottle)
        {
            typeof(BottleBehaviour).GetMethod("SimulateStep", Hidden)!.Invoke(bottle, new object[] { 0.05f, 0.05f });
        }

        private static Mixture Hydrogen(float moles)
        {
            var gas = Mixture.CreateMixture();
            gas.AddMoles(Molecules.Hydrogen, moles, out _);
            return gas;
        }

        [Test]
        public void ClosedVessel_FollowsTheGasLaw()
        {
            var pressure = new GasPressure();
            pressure.Close(1, Room);
            pressure.Step(Hydrogen(2 / MolarVolume), 1, 0.05, 1, Room, 0, out var released, out _);
            Assert.IsNull(released);
            Assert.AreEqual(3, pressure.Pressure, 0.01, "the air and twice as much hydrogen");
            pressure.Step(null, 0, 0.05, 1, 1.2 * Room, 0, out _, out _);
            Assert.AreEqual(3.6, pressure.Pressure, 0.01, "warmer gas needs more room");

            var gas = pressure.Open(out var volume);
            Assert.AreEqual(2 / MolarVolume, gas.GetMoles(Molecules.Hydrogen) * volume, 1E-4);
            Assert.AreEqual(1, pressure.Pressure);
        }

        [Test]
        public void SmallerOpening_GivesMorePressureForTheSameGas()
        {
            double Find(double opening)
            {
                var pressure = new GasPressure();
                for (var i = 0; i < 200; i++) pressure.Step(Hydrogen(0.01f), 1, 0.05, 1, Room, opening, out _, out _);
                return pressure.Overpressure;
            }

            //Note: 0.2 mol/s are 4.9 L/s, about what a hole of 0.2 cm² lets through with one atmosphere more
            Assert.Less(Find(7), 0.001);
            Assert.That(Find(0.2), Is.InRange(0.4, 1.1));
            Assert.Greater(Find(0.1), 2 * Find(0.2));
        }

        [Test]
        public void HeldGas_AllGetsOutInTheEnd()
        {
            var pressure = new GasPressure();
            var total = 0f;
            for (var i = 0; i < 400; i++)
            {
                pressure.Step(i < 20 ? Hydrogen(0.02f) : null, 1, 0.05, 1, Room, 0.2, out var gas, out var volume);
                if (gas != null) total += gas.GetMoles(Molecules.Hydrogen) * volume;
            }

            Assert.AreEqual(0.4f, total, 1E-4f);
            Assert.AreEqual(1, pressure.Pressure, 1E-6);
        }

        [Test]
        public void Steam_BecomesWaterWhenItCools()
        {
            Assert.AreEqual(1, GasPressure.GetMostPressure(Molecules.Water, 373.1), 0.01);
            Assert.That(GasPressure.GetMostPressure(Molecules.Water, 298.15), Is.InRange(0.025, 0.045), "measured: 0.031");

            var pressure = new GasPressure();
            pressure.Close(1, Room);
            var steam = Mixture.CreateMixture();
            steam.AddMoles(Molecules.Water, 0.03f, out _);
            pressure.Step(steam, 1, 0.05, 1, 380, 0, out _, out _);
            Assert.IsNull(pressure.Condense(1, 380, out _), "there is room for 0.041 mol");
            var drops = pressure.Condense(1, Room, out var volume);
            Assert.That(drops.GetMoles(Molecules.Water) * volume, Is.InRange(0.027f, 0.0295f));
        }

        [Test]
        public void MouthsOfVessels_HaveTheSizeOfRealOnes()
        {
            foreach (var (name, _) in LabToolBuilder.Containers)
            {
                var bottle = Create(name);
                var opening = _object.GetComponentInChildren<Vessel>().GetOpening(bottle.GetMaxVolume());
                Debug.Log($"MOUTH {name}: {opening:0.0} cm2");
                Assert.That(opening, Is.InRange(1, 200), name);
                Object.DestroyImmediate(_object);
            }
        }

        [Test]
        public void MarbleInAcidInAClosedFlask_RaisesThePressure()
        {
            var bottle = Create("Erlenmeyer Flask");
            Assert.IsTrue(bottle.GetOptions().Any(option => option.name == "Put a stopper on"));
            var acid = Mixture.Pure(Molecules.Water);
            acid.AddMoles(Molecules.Proton, 2, out _);
            acid.AddMoles(Molecules.Chloride, 2, out _);
            bottle.SetMixtureAndVolume(acid, 0.5f);
            bottle.AddSolidMolecule(Molecules.CalciumCarbonate, 0.05f);
            for (var i = 0; i < 20; i++) Step(bottle);
            Assert.AreEqual(1, bottle.Pressure, 0.01f, "the mouth is wide open");
            bottle.Close();
            Assert.IsTrue(bottle.IsClosed);
            Assert.IsTrue(Pouring.IsFull(bottle));
            Assert.IsFalse(bottle.CanReceive(Molecules.Zinc, out _));
            Assert.AreEqual(0, bottle.GetPourableVolume());
            bottle.AddSolidMolecule(Molecules.CalciumCarbonate, 0.1f);
            for (var i = 0; i < 400; i++) Step(bottle);
            Debug.Log($"MARBLE {bottle.Pressure}");
            Assert.Greater(bottle.Pressure, 1 + Stopper.Hold);
        }

        [Test]
        public void ClosedFlask_BoilsLaterThanAnOpenOne()
        {
            float Heat(bool isClosed, out float pressure)
            {
                var bottle = Create("Round Bottom Flask");
                bottle.SetMixtureAndVolume(Mixture.Pure(Molecules.Water), 0.3f);
                if (isClosed) bottle.Close();
                bottle.SetHeatPower(1500, 1300);
                for (var i = 0; i < 1800; i++) Step(bottle);
                pressure = bottle.Pressure;
                var celsius = bottle.GetMixture().GetTemperature() - 273.15f;
                Object.DestroyImmediate(_object);
                return celsius;
            }

            Assert.AreEqual(100, Heat(false, out var open), 0.5f);
            Assert.AreEqual(1, open, 0.01f);
            var celsius = Heat(true, out var closed);
            Debug.Log($"BOIL {celsius} C, {closed} atm");
            Assert.Greater(celsius, 105);
            Assert.Greater(closed, 1.5f);
        }

        [Test]
        public void Explosion_ShakesLessFromFarAway()
        {
            Assert.AreEqual(1, ViewShake.GetTrauma(0, 1));
            Assert.Greater(ViewShake.GetTrauma(10, 1), ViewShake.GetTrauma(40, 1));
            Assert.AreEqual(0, ViewShake.GetTrauma(200, 1));
        }

        [Test]
        public void Beaker_TakesNoStopper()
        {
            Assert.IsFalse(Create("Beaker").GetOptions().Any(option => option.name.Contains("stopper")));
        }

        [Test]
        public void SolidInAnEmptyFlask_WaitsForTheLiquid()
        {
            var bottle = Create("Erlenmeyer Flask");
            var empty = bottle.GetMass();
            Assert.IsTrue(bottle.CanReceive(Molecules.Zinc, out _));
            bottle.Receive(Molecules.Zinc, 0.1f, 0, SolidForm.Granules);
            bottle.Receive(Molecules.Copper, 0.05f, 0, SolidForm.Powder);
            Assert.IsTrue(bottle.IsDry);
            Assert.AreEqual(0.1f * Molecules.Zinc.GetMass() + 0.05f * Molecules.Copper.GetMass(), bottle.GetMass() - empty, 0.01f);
            Assert.AreEqual(0, bottle.GetPourableVolume(), "solids do not flow");
            for (var i = 0; i < 20; i++) Step(bottle);

            ((IMixtureContainer)bottle).AddMixture(Mixture.Pure(Molecules.Water), 0.2f);
            Assert.IsFalse(bottle.IsDry);
            Assert.AreEqual(0.1f, bottle.GetMixture().GetMoles(Molecules.Zinc) * bottle.GetVolume(), 1E-4f);
            Assert.AreEqual(0.1f * SolidForm.Granules.GetSurface(Molecules.Zinc),
                bottle.GetMixture().GetSurface(Molecules.Zinc) * bottle.GetVolume(), 0.1f, "still granules");
        }

        [Test]
        public void DrySolid_CanBeTakenOutAgain()
        {
            var bottle = Create("Erlenmeyer Flask");
            var empty = bottle.GetMass();
            bottle.Receive(Molecules.Zinc, 0.1f, 0, SolidForm.Granules);
            Assert.AreEqual(SolidForm.Granules, bottle.GetForm());
            var grams = bottle.TakeSolid(2, out var water);
            Assert.AreEqual(2, grams, 1E-3f);
            Assert.AreEqual(0, water);
            Assert.AreEqual(0.1f * Molecules.Zinc.GetMass() - 2, bottle.GetMass() - empty, 0.01f);
            bottle.TakeSolid(100, out _);
            Assert.IsTrue(bottle.IsEmpty());
        }

        [Test]
        public void Salt_DissolvesFasterWhenItIsStirred()
        {
            float Dissolve(bool isStirred)
            {
                var bottle = Create("Beaker");
                bottle.SetMixtureAndVolume(Mixture.Pure(Molecules.Water), 1);
                for (var i = 0; i < 1200; i++) Step(bottle);
                Assert.Less(bottle.Stirring, 0.01f, "it is at rest after a minute");
                bottle.AddSolidMolecule(Molecules.SodiumChloride, 0.5f, SolidForm.Granules);
                if (isStirred) bottle.GetOptions().Single(option => option.name == "Stir").onClick();
                for (var i = 0; i < 200; i++) Step(bottle);
                var left = bottle.GetMixture().GetMoles(Molecules.SodiumChloride) * bottle.GetVolume();
                Object.DestroyImmediate(_object);
                return 0.5f - left;
            }

            var (still, stirred) = (Dissolve(false), Dissolve(true));
            Debug.Log($"SALT {still} {stirred}");
            Assert.Greater(stirred, 1.8f * still);
        }

        [Test]
        public void Portion_HoldsOneForm()
        {
            var portion = new SolidPortion();
            portion.Add(Molecules.Zinc, 1, 0, SolidForm.Granules);
            Assert.IsTrue(portion.CanAdd(Molecules.Zinc, SolidForm.Granules, out _));
            Assert.IsFalse(portion.CanAdd(Molecules.Zinc, SolidForm.Powder, out var problem));
            Assert.AreEqual("There is granules already", problem);
            Assert.AreEqual(SolidForm.Granules, portion.Take(1).Form);
        }

        [Test]
        public void LedGas_KeepsAllOfItAndPrefersTheOneThatIsNotSteam()
        {
            var led = new LedGas();
            var gas = Hydrogen(0.01f);
            gas.AddMoles(Molecules.Water, 0.02f, out _);
            led.Add(gas, 1);
            var total = 0.0;
            for (var i = 0; i < 400; i++)
            {
                var (molecule, flow) = led.Next(0.05, 0.05);
                if (molecule == null) break;
                if (molecule == Molecules.Hydrogen) total += flow * 0.05;
            }

            Assert.AreEqual(0.01, total, 1E-4);
            Assert.IsNull(led.Next(0.05, 0.05).Gas);
        }

        [Test]
        public void HydrogenOverHotCopperOxide_MakesCopper()
        {
            _object = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(LabToolBuilder.ToolFolder + "Crucible.prefab"));
            var crucible = _object.GetComponentInChildren<Crucible>();
            crucible.Receive(Molecules.CopperOxide, 0.02f, 0, SolidForm.Powder);
            var tube = new GasTube((_, _) => { });
            tube.LeadTo(crucible.GasTube);
            for (var i = 0; i < 2400; i++)
            {
                tube.Put(Hydrogen(0.0002f), 1);
                tube.Deliver();
                var led = (LedGas)typeof(Crucible).GetField("_gas", Hidden)!.GetValue(crucible);
                var (gas, flow) = led.Next(0.05, 0.05);
                crucible.Content.Sample.LeadGas(gas, flow);
                crucible.Content.Sample.Step(0.05, 1500, 1000, 298, 25, 0.9);
            }

            Assert.Greater(crucible.Content.Sample.Solids.GetValueOrDefault(Molecules.Copper), 0.015f);
        }
    }
}
