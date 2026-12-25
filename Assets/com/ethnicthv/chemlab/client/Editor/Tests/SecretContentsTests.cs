using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.editor;
using com.ethnicthv.chemlab.client.game;
using com.ethnicthv.chemlab.client.game.room;
using com.ethnicthv.chemlab.client.game.tool;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.tests
{
    /// <summary>
    /// What the player has to find out stays unknown, whichever way it leaves its vessel.
    /// </summary>
    public class SecretContentsTests
    {
        private readonly List<GameObject> _objects = new();
        private Substance _acid;

        [SetUp]
        public void SetUp()
        {
            _acid = new Substance("Unknown Acid", Molecules.HydrochloricAcid, (Molecules.Proton, 1), (Molecules.Chloride, 1)).WithSecret("1 M");
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var thing in _objects) Object.DestroyImmediate(thing);
            _objects.Clear();
        }

        private T Create<T>(string tool)
        {
            _objects.Add(Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(LabToolBuilder.ToolFolder + tool + ".prefab")));
            return _objects[^1].GetComponentInChildren<T>();
        }

        private static Mixture CreateSteam()
        {
            var steam = Mixture.Pure(Molecules.Water);
            steam.SetTemperature(375.5f);
            return steam;
        }

        private BottleBehaviour CreateBottleWithSecret()
        {
            var bottle = Create<BottleBehaviour>("Beaker");
            ((IMixtureContainer)new SubstanceSupply(_acid)).TryPourInto(bottle, 0.05f);
            return bottle;
        }

        private void Lead(BottleBehaviour from, Component to)
        {
            from.GetDropOptions(to.gameObject).First(option => option.name == "Lead gas into").onClick();
            from.GasTube.Put(CreateSteam(), 1);
            typeof(BottleBehaviour).GetMethod("DeliverGas", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(from, null);
        }

        private void AssertHasSecret(SecretContents secrets)
        {
            Assert.IsNotNull(secrets);
            CollectionAssert.AreEqual(new[] { _acid }, secrets.FindUnknown());
        }

        [Test]
        public void Gas_TakesItToAnotherBottle()
        {
            var other = Create<BottleBehaviour>("Erlenmeyer Flask");
            Lead(CreateBottleWithSecret(), other);
            AssertHasSecret(other.Secrets);
        }

        [Test]
        public void Gas_TakesItToSolidsInACrucible()
        {
            var crucible = Create<Crucible>("Crucible");
            crucible.Receive(Molecules.CalciumOxide, 0.01f, 0, SolidForm.Powder);
            Lead(CreateBottleWithSecret(), crucible);
            AssertHasSecret(crucible.Secrets);
        }

        [Test]
        public void Tongs_TakeItWithAPiece()
        {
            var (crucible, tongs) = (Create<Crucible>("Crucible"), Create<Tongs>("Crucible Tongs"));
            crucible.Receive(Molecules.Zinc, 0.1f, 0, SolidForm.Ribbon);
            crucible.Secrets.Add(new SecretContents(_acid));
            tongs.Use(crucible.gameObject, 0.1f, 0);
            Assert.IsFalse(tongs.Content.IsEmpty);
            AssertHasSecret(tongs.Content.Secrets);
        }

        [Test]
        public void Crucible_ForgetsItWhenItWasEmpty()
        {
            var solids = new HeatedSolids();
            solids.Add(Molecules.SilverChloride, 0.01f, 0, SolidForm.Powder);
            solids.Secrets.Add(new SecretContents(_acid));
            var part = solids.Take(100);
            Assert.IsTrue(solids.IsEmpty);
            AssertHasSecret(part.Secrets);
            solids.Add(Molecules.CalciumOxide, 0.01f, 0, SolidForm.Powder);
            Assert.IsEmpty(solids.Secrets.FindUnknown());
        }

        [Test]
        public void Portion_GivesItAwayWithItsLastGrain()
        {
            var portion = new SolidPortion();
            portion.Add(Molecules.SilverChloride, 0.01f);
            portion.Secrets.Add(new SecretContents(_acid));
            AssertHasSecret(portion.Take(0.1f).Secrets);
            AssertHasSecret(portion.Secrets);
            AssertHasSecret(portion.Take(100).Secrets);
            Assert.IsEmpty(portion.Secrets.FindUnknown());
        }
    }
}
