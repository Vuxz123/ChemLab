using System.Linq;
using com.ethnicthv.chemlab.client.core.game.hand;
using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.editor;
using com.ethnicthv.chemlab.client.game;
using com.ethnicthv.chemlab.client.game.device;
using com.ethnicthv.chemlab.client.game.room;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.tests
{
    public class OpticalAnalyzerTests
    {
        private GameObject _room;
        private GameObject _tube;
        private GameObject _beaker;
        private OpticalAnalyzer _analyzer;
        private ToolSlot _holder;

        [SetUp]
        public void SetUp()
        {
            _room = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(LabRoomBuilder.RoomPath));
            _analyzer = _room.GetComponentInChildren<OpticalAnalyzer>();
            _holder = _analyzer.GetComponentInChildren<ToolSlot>();
            _tube = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(LabToolBuilder.ToolFolder + LabToolBuilder.SampleTube + ".prefab"));
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_tube);
            Object.DestroyImmediate(_beaker);
            Object.DestroyImmediate(_room);
        }

        private void Fill(Mixture mixture)
        {
            var bottle = _tube.GetComponentInChildren<BottleBehaviour>();
            bottle.SetMixtureAndVolume(mixture, bottle.GetMaxVolume() / 2);
        }

        [Test]
        public void Holder_TakesOnlyTheSampleTube()
        {
            Assert.IsTrue(_holder.Fits(_tube.transform));
            _beaker = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(LabToolBuilder.ToolFolder + "Beaker.prefab"));
            Assert.IsFalse(_holder.Fits(_beaker.transform));
        }

        [Test]
        public void Measuring_TakesSomeSeconds()
        {
            Assert.AreEqual("no sample in it", _analyzer.GetReading());
            _holder.Put(_tube.transform);
            Assert.AreEqual("the sample is empty", _analyzer.GetReading());
            Fill(Mixture.Pure(Molecules.Ethanol));
            Assert.AreEqual("Measure", _analyzer.GetOperation(0));
        }

        [Test]
        public void Result_IsWhatIsDissolvedWithItsConcentration()
        {
            var mixture = Mixture.Pure(Molecules.Water);
            mixture.AddMoles(Molecules.Ethanol, 0.5f, out _);
            var found = OpticalAnalyzer.Measure(mixture);
            CollectionAssert.AreEqual(new[] { Molecules.Water, Molecules.Ethanol }, found.Select(entry => entry.Molecule));
            Assert.AreEqual(0.5f, found[1].Concentration, 0.001f);
        }

        [Test]
        public void Result_DoesNotNameTheUnknown()
        {
            var acid = SubstanceCatalog.CreateUnknownAcid(Molecules.HydrochloricAcid);
            var contents = new SecretContents(acid);
            var found = new[] { (Molecules.Water, 55f), (Molecules.SodiumIon, 0.2f), (Molecules.Chloride, 0.1f) };
            CollectionAssert.AreEqual(new[] { (Molecules.Water, 55f), (Molecules.SodiumIon, 0.2f), (null, 0.1f) }, OpticalAnalyzer.Hide(found, contents));
            acid.FindOut();
            CollectionAssert.AreEqual(found, OpticalAnalyzer.Hide(found, contents));
        }

        private class Dish : ISolidSource
        {
            public Substance Content;
            public SecretContents Secrets => new(Content);
            public Molecule FindSolid() => Content.Molecule;
            public float TakeSolid(float grams, out float water) => water = 0;
        }

        [Test]
        public void Microscope_DoesNotNameTheUnknown()
        {
            var salt = SubstanceCatalog.CreateUnknownSalt(Molecules.SodiumChloride);
            StringAssert.StartsWith("Only small crystals", Microscope.Describe(new Dish { Content = salt }));
            Assert.AreEqual("Look through", Microscope.Describe(new Dish { Content = new Substance("Salt", Molecules.SodiumChloride) }));
            salt.FindOut();
            Assert.AreEqual("Look through", Microscope.Describe(new Dish { Content = salt }));
            Assert.AreEqual("The dish is empty", Microscope.Describe(null));
        }

        [Test]
        public void CloudySample_CannotBeMeasured()
        {
            var mixture = Mixture.Pure(Molecules.Water);
            mixture.AddMoles(Molecules.Copper, 0.1f, out _);
            Assert.IsNull(OpticalAnalyzer.Measure(mixture));
        }
    }
}
