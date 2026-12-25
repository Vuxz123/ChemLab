using System.Reflection;
using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.editor;
using com.ethnicthv.chemlab.client.game;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;
using com.ethnicthv.chemlab.engine.reaction;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.tests
{
    public class UnderlayerTests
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
            Object.DestroyImmediate(_object);
        }

        private BottleBehaviour Create(string tool, float liters)
        {
            _object = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(LabToolBuilder.ToolFolder + tool + ".prefab"));
            var bottle = _object.GetComponentInChildren<BottleBehaviour>();
            //Note: nothing does that outside of the play mode
            typeof(BottleBehaviour).GetMethod("Awake", Hidden)!.Invoke(bottle, null);
            typeof(BottleBehaviour).GetField("_environmentTemperature", Hidden)!.SetValue(bottle, 298f);
            bottle.SetMixtureAndVolume(Mixture.Pure(Molecules.Water), liters);
            return bottle;
        }

        private static void AddAcid(BottleBehaviour bottle, float portion, int count)
        {
            for (var i = 0; i < count; i++) ((IMixtureContainer)bottle).AddMixture(Mixture.Pure(Molecules.SulfuricAcid), portion);
        }

        [Test]
        public void AcidFromAPipet_LiesUnderTheWaterOfATestTube()
        {
            var bottle = Create("Test Tube", 0.008f);
            var mass = bottle.GetMass();
            AddAcid(bottle, 0.0004f, 8);
            Assert.IsNotNull(bottle.Underlayer);
            Assert.IsNull(bottle.Layers);
            Assert.AreEqual(0.0112f, bottle.GetVolume(), 1E-5f);
            Assert.AreEqual(0.0032f * 1830, bottle.GetMass() - mass, 0.1f);
            Assert.AreEqual(0.0032f * 18.7f, bottle.GetMixture().GetMoles(Molecules.SulfuricAcid) * bottle.GetVolume(), 0.002f);
            for (var i = 0; i < 100; i++) bottle.SimulateTick();
            Assert.IsNotNull(bottle.Underlayer, "nothing stirs it");
            Assert.AreEqual(0.0112f, bottle.GetVolume(), 0.0005f);
        }

        [Test]
        public void AcidThatIsPouredFast_Mixes()
        {
            var bottle = Create("Test Tube", 0.008f);
            AddAcid(bottle, 0.0004f, 4);
            AddAcid(bottle, 0.002f, 1);
            Assert.IsNull(bottle.Underlayer);
            Assert.AreEqual(0.0116f, bottle.GetVolume(), 1E-5f);
        }

        [Test]
        public void AcidInABeaker_Mixes()
        {
            var bottle = Create("Beaker", 0.1f);
            AddAcid(bottle, 0.0004f, 8);
            Assert.IsNull(bottle.Underlayer);
        }

        [Test]
        public void Tube_LetsTheUpperLiquidOutFirst()
        {
            var bottle = Create("Test Tube", 0.008f);
            AddAcid(bottle, 0.0004f, 8);
            Assert.Greater(bottle.GetPourableMixture().GetMoles(Molecules.Water), 55);
            Assert.AreEqual(0.008f, bottle.GetPourableVolume(), 1E-5f);
            bottle.TakeVolume(0.003f);
            Assert.IsNotNull(bottle.Underlayer);
            bottle.TakeVolume(bottle.GetPourableVolume());
            Assert.IsNull(bottle.Underlayer);
            Assert.AreEqual(0.0032f, bottle.GetVolume(), 1E-5f);
        }

        [Test]
        public void Solids_StirItUp()
        {
            var bottle = Create("Test Tube", 0.008f);
            AddAcid(bottle, 0.0004f, 8);
            bottle.AddSolidMolecule(Molecules.SodiumChloride, 0.001f);
            Assert.IsNull(bottle.Underlayer);
        }
    }
}
