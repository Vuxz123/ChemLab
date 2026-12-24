using System.Reflection;
using com.ethnicthv.chemlab.client.editor;
using com.ethnicthv.chemlab.client.game;
using com.ethnicthv.chemlab.engine;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;
using com.ethnicthv.chemlab.engine.reaction;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.tests
{
    /// <summary>
    /// A bottle has to get to the same result when the time of the laboratory is faster.
    /// </summary>
    public class LabTimeTests
    {
        private const BindingFlags Hidden = BindingFlags.NonPublic | BindingFlags.Instance;

        private GameObject _object;

        [OneTimeSetUp]
        public void RegisterReactions()
        {
            Assert.IsNotNull(StaticReactions.SodiumDissolution);
        }

        [TearDown]
        public void TearDown()
        {
            TickClock.Reset();
            Object.DestroyImmediate(_object);
        }

        private BottleBehaviour Create(float liters, params (Molecule, float)[] content)
        {
            Object.DestroyImmediate(_object);
            _object = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(LabToolBuilder.ToolFolder + "Test Tube.prefab"));
            var bottle = _object.GetComponentInChildren<BottleBehaviour>();
            //Note: nothing does that outside of the play mode
            typeof(BottleBehaviour).GetMethod("Awake", Hidden)!.Invoke(bottle, null);
            typeof(BottleBehaviour).GetField("_environmentTemperature", Hidden)!.SetValue(bottle, 298f);

            var mixture = Mixture.CreateMixture();
            foreach (var (molecule, moles) in content) mixture.AddMoles(molecule, moles, out _);
            bottle.SetMixtureAndVolume(mixture, liters);
            return bottle;
        }

        private static BottleBehaviour Run(BottleBehaviour bottle, float labSeconds, float speed)
        {
            TickClock.Speed = speed;
            var ticks = Mathf.RoundToInt(labSeconds / TickClock.LabSecondsPerTick);
            for (var i = 0; i < ticks; i++) bottle.SimulateTick();
            return bottle;
        }

        [TestCase(60)]
        [TestCase(3600)]
        public void ColdBottle_GetsWarmAsItWould(float speed)
        {
            float After(float usedSpeed)
            {
                var bottle = Create(0.01f, (Molecules.Water, 55));
                bottle.GetMixture().SetTemperature(350);
                return Run(bottle, 180, usedSpeed).GetMixture().GetTemperature();
            }

            Assert.AreEqual(After(1), After(speed), 0.5f);
        }

        [TestCase(60)]
        [TestCase(3600)]
        public void HotPlate_HeatsAsItWould(float speed)
        {
            float After(float usedSpeed)
            {
                var bottle = Create(0.01f, (Molecules.Water, 55));
                bottle.SetHeatPower(20, 500);
                return Run(bottle, 180, usedSpeed).GetMixture().GetTemperature();
            }

            Assert.Greater(After(1), 305);
            Assert.AreEqual(After(1), After(speed), 5);
        }

        [Test]
        public void Zinc_DissolvesWithinAMinuteOfThePlayer()
        {
            //Note: too little to be shown, as that needs the play mode
            var bottle = Create(0.01f, (Molecules.Water, 55), (Molecules.Zinc, 0.001f), (Molecules.Proton, 1), (Molecules.Chloride, 1));
            var before = bottle.GetVolume() * bottle.GetMixture().GetMoles(Molecules.Zinc);
            Run(bottle, 10, 1);
            Assert.AreEqual(before, bottle.GetVolume() * bottle.GetMixture().GetMoles(Molecules.Zinc), before * 0.01f);

            Run(bottle, 40 * 3600, TickClock.FastestSpeed);
            Assert.AreEqual(0, bottle.GetVolume() * bottle.GetMixture().GetMoles(Molecules.Zinc), before * 0.01f);
        }
    }
}
