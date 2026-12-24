using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.client.api.core;
using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.core.game;
using com.ethnicthv.chemlab.client.game.room;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;
using com.ethnicthv.chemlab.engine.reaction;
using NUnit.Framework;

namespace com.ethnicthv.chemlab.client.tests
{
    public class SubstanceTests
    {
        private class FakeTranslator : ITranslator
        {
            private readonly Dictionary<string, string> _map = new();
            public string Translate(string key) => _map.TryGetValue(key, out var value) ? value : key;
            public void AddTranslation(string key, string value) => _map[key] = value;
            public bool HasTranslation(string key) => _map.ContainsKey(key);
        }

        private class FakeBottle : IMixtureContainer, ISolidContainer
        {
            private Mixture _mixture;
            private float _volume;
            public float GetMaxVolume() => 1;
            public float GetVolume() => _volume;
            public void SetVolume(float volume) => _volume = volume;
            public Mixture GetMixture() => _mixture;
            public void SetMixture(Mixture mixture) => _mixture = mixture;
            public void SetMixtureAndVolume(Mixture mixture, float volume) => (_mixture, _volume) = (mixture, volume);
            public (Mixture mixture, float volume) GetMixtureAndVolume() => (_mixture, _volume);
            public bool IsEmpty() => _mixture == null || _volume <= 0;
            public void Clear() => SetMixtureAndVolume(null, 0);
            public void AddSolidMolecule(Molecule solid, float moles) => _mixture.AddMoles(solid, moles / _volume, out _);
            public void RemoveSolidMolecule(Molecule solid) { }
            public bool IsSolidEmpty() => false;
            public void ClearSolid() { }
            public bool ContainsSolidMolecule(Molecule solid) => _mixture.ContainMolecule(solid);
            public float GetSolidMoleculeAmount(Molecule solid) => _mixture.GetMoles(solid);
            public bool TryGetSolidMoleculeAmount(Molecule solid, out float amount) => (amount = _mixture.GetMoles(solid)) > 0;
        }

        private class FakeDish : ISolidContainer
        {
            public Molecule Solid;
            public float Moles;
            public void AddSolidMolecule(Molecule solid, float moles) => (Solid, Moles) = (solid, Moles + moles);
            public void RemoveSolidMolecule(Molecule solid) { }
            public bool IsSolidEmpty() => Solid == null;
            public void ClearSolid() => Solid = null;
            public bool ContainsSolidMolecule(Molecule solid) => Solid == solid;
            public float GetSolidMoleculeAmount(Molecule solid) => Moles;
            public bool TryGetSolidMoleculeAmount(Molecule solid, out float amount) => (amount = Moles) > 0;
        }

        [OneTimeSetUp]
        public void RegisterReactions()
        {
            Assert.IsNotNull(StaticReactions.SodiumDissolution);
        }

        internal static List<Substance> GetAll()
        {
            var translator = new FakeTranslator();
            MoleculeNames.AddTo(translator);
            return SubstanceCatalog.GetAll(translator, Molecule.GetAllMolecules());
        }

        private static Substance Get(string name) => GetAll().Single(substance => substance.Name == name);

        [Test]
        public void Common_FillsTheCabinetsWithDifferentJars()
        {
            var common = GetAll().Take(SubstanceCatalog.CommonCount).ToList();
            Assert.That(common.Count(substance => substance.IsSolid), Is.InRange(10, 25));
            Assert.That(common.Count(substance => !substance.IsSolid), Is.InRange(8, 20));
            Assert.That(common.Select(substance => substance.Name), Is.Unique);
        }

        [Test]
        public void Liquids_StayTheSameInTheirJar()
        {
            foreach (var substance in GetAll().Take(SubstanceCatalog.CommonCount).Where(substance => !substance.IsSolid))
            {
                var mixture = substance.CreateMixture();
                var volume = 1f;
                for (var i = 0; i < 100; i++)
                {
                    mixture.Tick(out var changed);
                    if (changed) mixture.ReleaseGas(ref volume, out _);
                }

                Assert.AreEqual(1, volume, 0.02f, substance.Name + " shrinks or grows");
                Assert.AreEqual(298.15f, mixture.GetTemperature(), 3, substance.Name + " heats up");
            }
        }

        [Test]
        public void All_HasNoIonsAndNoGases()
        {
            var names = GetAll().Select(substance => substance.Name).ToList();
            Assert.That(names, Is.Unique);
            Assert.That(names, Has.Member("Silver Chloride").And.Member("Aniline"));
            Assert.That(names, Has.None.EqualTo("Sodium Ion").And.None.EqualTo("Carbon Dioxide").And.None.EqualTo("Chloride"));
        }

        [Test]
        public void Search_LooksAtNamesAndFormulas()
        {
            Assert.AreEqual("Sodium", SubstanceCatalog.Search(GetAll(), " sodium ")[0].Name);
            Assert.That(SubstanceCatalog.Search(GetAll(), "chlor").Select(substance => substance.Name),
                Has.Member("Hydrochloric Acid").And.Member("Barium Chloride").And.None.EqualTo("Water"));
            Assert.That(SubstanceCatalog.Search(GetAll(), "AgNO3").Select(substance => substance.Name),
                Has.Member("Silver Nitrate"));
            Assert.AreEqual(GetAll().Count, SubstanceCatalog.Search(GetAll(), "").Count);
            Assert.IsEmpty(SubstanceCatalog.Search(GetAll(), "unobtainium"));
        }

        [TestCase("H2SO4", "Sulfuric Acid")]
        [TestCase("H2SO4", "Dilute Sulfuric Acid")]
        [TestCase("CH3COOH", "Acetic Acid")]
        [TestCase("Ca(OH)2", "Calcium Hydroxide")]
        [TestCase("hcl", "Hydrochloric Acid")]
        public void Search_UnderstandsTheUsualFormulas(string formula, string name)
        {
            Assert.That(SubstanceCatalog.Search(GetAll(), formula).Select(substance => substance.Name), Has.Member(name));
        }

        [Test]
        public void PouringALiquid_FillsTheBottleAndNeverEmptiesTheJar()
        {
            var (bottle, water) = (new FakeBottle(), Get("Water"));
            for (var i = 0; i < 2; i++) Choose(water, bottle, "Pour 100 mL");
            Assert.AreEqual(0.2f, bottle.GetVolume(), 0.001f);
            Choose(water, bottle, "Fill up");
            Assert.AreEqual(1, bottle.GetVolume(), 0.001f);
            Assert.AreEqual(Molecules.Water.GetPureConcentration(), bottle.GetMixture().GetMoles(Molecules.Water), 0.5f);
            Assert.That(GetNames(water, bottle), Has.None.Contains("Pour").And.None.EqualTo("Fill up"));
        }

        [Test]
        public void PouringALiquid_OffersOnlyWhatFits()
        {
            var bottle = new FakeBottle();
            bottle.SetMixtureAndVolume(Mixture.Pure(Molecules.Water), 0.95f);
            Assert.That(GetNames(Get("Water"), bottle), Has.Member("Pour 10 mL").And.None.EqualTo("Pour 100 mL"));
        }

        [Test]
        public void TakingASolid_AddsItsMass()
        {
            var (dish, zinc) = (new FakeDish(), Get("Zinc"));
            Choose(zinc, dish, "Add 5 g");
            Assert.AreEqual(Molecules.Zinc, dish.Solid);
            Assert.AreEqual(5 / Molecules.Zinc.GetMass(), dish.Moles, 0.0001f);

            var bottle = new FakeBottle();
            Assert.That(GetNames(zinc, bottle), Has.None.Contains("Add"), "nothing to put it in");
            bottle.SetMixtureAndVolume(Mixture.Pure(Molecules.Water), 0.5f);
            Choose(zinc, bottle, "Add 5 g");
            Assert.AreEqual(10 / Molecules.Zinc.GetMass(), bottle.GetMixture().GetMoles(Molecules.Zinc), 0.0001f);
        }

        [Test]
        public void ADishWithAnotherSolid_OffersNothing()
        {
            var dish = new FakeDish { Solid = Molecules.Copper, Moles = 1 };
            Assert.That(GetNames(Get("Zinc"), dish), Has.None.Contains("Add"));
            Assert.That(GetNames(Get("Water"), dish), Has.None.Contains("Pour"));
        }

        private static IEnumerable<string> GetNames(Substance substance, object target)
        {
            return new SubstanceSupply(substance).GetOptions(target).Select(option => option.name);
        }

        private static void Choose(Substance substance, object target, string name)
        {
            new SubstanceSupply(substance).GetOptions(target).Single(option => option.name == name).onClick();
        }
    }
}
