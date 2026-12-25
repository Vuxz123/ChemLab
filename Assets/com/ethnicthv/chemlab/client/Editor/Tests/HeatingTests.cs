using System.Linq;
using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.core.game.hand;
using com.ethnicthv.chemlab.client.editor;
using com.ethnicthv.chemlab.client.game;
using com.ethnicthv.chemlab.client.game.effect;
using com.ethnicthv.chemlab.client.game.room;
using com.ethnicthv.chemlab.client.game.tool;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.tests
{
    public class HeatingTests
    {
        private GameObject _crucible;
        private GameObject _other;

        [SetUp]
        public void SetUp()
        {
            _crucible = Create("Crucible");
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_crucible);
            Object.DestroyImmediate(_other);
        }

        private static GameObject Create(string name)
        {
            return Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(LabToolBuilder.ToolFolder + name + ".prefab"));
        }

        [TestCase("Iron Stand", "Place", true)]
        [TestCase("Hot Plate", "Plate", true)]
        [TestCase("Test Tube Rack", "Hole", false)]
        [TestCase("Titration Stand", "Plate", false)]
        public void Crucible_StandsOnlyWhereItCanBeHeated(string name, string place, bool isExpected)
        {
            _other = Create(name);
            var slot = _other.GetComponentsInChildren<ToolSlot>().First(slot => slot.name == place);
            Assert.AreEqual(isExpected, slot.Fits(_crucible.transform));
        }

        [TestCase("Iron Stand", "Place")]
        [TestCase("Hot Plate", "Plate")]
        public void Flasks_StillStandThere(string name, string place)
        {
            _other = Create(name);
            var flask = Create("Test Tube");
            Assert.IsTrue(_other.GetComponentsInChildren<ToolSlot>().First(slot => slot.name == place).Fits(flask.transform));
            Object.DestroyImmediate(flask);
        }

        [Test]
        public void Crucible_KeepsMoreThanOneSolidUntilItIsFull()
        {
            var crucible = _crucible.GetComponentInChildren<Crucible>();
            var empty = crucible.GetMass();
            crucible.Receive(Molecules.CalciumCarbonate, 0.1f, 0, SolidForm.Powder);
            Assert.IsTrue(crucible.CanReceive(Molecules.Copper, out _));
            crucible.Receive(Molecules.Copper, 0.01f, 0, SolidForm.Powder);
            Assert.AreEqual(empty + 10.009f + 0.635f, crucible.GetMass(), 0.01f);
            Assert.AreEqual(Molecules.CalciumCarbonate, crucible.FindSolid());
            crucible.Receive(Molecules.Copper, 1, 0, SolidForm.Powder);
            Assert.IsFalse(crucible.CanReceive(Molecules.Copper, out var problem));
            Assert.IsNotNull(problem);
        }

        [Test]
        public void HeatedSolids_AreTakenByTheirMass()
        {
            var solids = new HeatedSolids();
            solids.Sample.Add(Molecules.CalciumOxide, 0.1f);
            var part = solids.Take(2);
            Assert.AreEqual(2, part.Grams, 0.001f);
            Assert.AreEqual(Molecules.CalciumOxide, part.Solid);
            Assert.AreEqual(5.608f - 2, solids.Mass, 0.001f);
            solids.Take(100);
            Assert.IsTrue(solids.IsEmpty);
        }

        [Test]
        public void SolidTransfer_MovesOutOfTheCrucible()
        {
            _other = Create("Evaporating Dish");
            var solids = new HeatedSolids();
            solids.Sample.Add(Molecules.CalciumOxide, 0.01f);
            var dish = _other.transform.GetChild(0).gameObject;
            Assert.AreEqual("Add solid", SolidTransfer.GetUse(solids, dish));
            solids.Take(1);
            Assert.IsNull(SolidTransfer.GetUse(solids, dish));
        }

        [Test]
        public void Glow_StartsWithRedHeat()
        {
            Assert.AreEqual(0, HeatDisplay.GetGlow(600));
            Assert.Greater(HeatDisplay.GetGlow(1000), 0.2f);
            Assert.AreEqual(1, HeatDisplay.GetGlow(1500));
        }

        [Test]
        public void Tongs_TakeMetalsButNoPowders()
        {
            _other = Create("Crucible Tongs");
            var tongs = _other.GetComponentInChildren<Tongs>();
            var crucible = _crucible.GetComponentInChildren<Crucible>();
            Assert.IsNull(tongs.GetUse(crucible.gameObject, out _));
            crucible.Receive(Molecules.CalciumOxide, 0.01f, 0, SolidForm.Powder);
            Assert.IsNull(tongs.GetUse(crucible.gameObject, out _));
            crucible.Receive(Molecules.Magnesium, 0.2f, 0, SolidForm.Powder);
            Assert.AreEqual("Take a piece", tongs.GetUse(crucible.gameObject, out _));
        }

        [Test]
        public void Wire_BringsTheColorOfAJarOrASolution()
        {
            _other = Create("Flame Test Wire");
            var wire = _other.GetComponentInChildren<FlameWire>();
            Assert.IsNull(wire.FlameColor);

            var flask = Create("Small Erlenmeyer Flask");
            flask.GetComponentInChildren<BottleBehaviour>().SetMixtureAndVolume(SubstanceTests.GetAll()
                .Single(substance => substance.Name == "Limewater").CreateMixture(), 0.05f);
            wire.Use(flask.transform.GetChild(0).gameObject, 0.02f, 0);
            Assert.Greater(wire.FlameColor.Value.r, 0.8f);
            Object.DestroyImmediate(flask);
        }
    }
}
