using com.ethnicthv.chemlab.client.game.room;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;
using com.ethnicthv.chemlab.engine.reaction;
using NUnit.Framework;

namespace com.ethnicthv.chemlab.client.tests
{
    public class NewSubstanceTests
    {
        [OneTimeSetUp]
        public void RegisterReactions()
        {
            Assert.IsNotNull(StaticReactions.SodiumDissolution);
        }

        private static Substance Find(string text) => SubstanceCatalog.Search(SubstanceTests.GetAll(), text)[0];

        [TestCase("Aluminum", "Aluminum")]
        [TestCase("Nickel", "Nickel")]
        [TestCase("Al2(SO4)3", "Aluminum Sulfate")]
        [TestCase("AlCl3", "Aluminum Chloride")]
        [TestCase("NiSO4", "Nickel(II) Sulfate")]
        [TestCase("KBr", "Potassium Bromide")]
        public void Solid_CanBeFound(string text, string name)
        {
            var substance = Find(text);
            Assert.AreEqual(name, substance.Name);
            Assert.IsTrue(substance.IsSolid);
        }

        [TestCase("bleach")]
        [TestCase("sodium hypochlorite")]
        [TestCase("NaClO")]
        public void Bleach_IsALiquid(string text)
        {
            var substance = Find(text);
            Assert.AreEqual("Bleach (Sodium Hypochlorite)", substance.Name);
            Assert.IsFalse(substance.IsSolid);
        }

        private static Mixture Wait(Mixture mixture, float seconds, out float volume)
        {
            volume = 1f;
            for (var i = 0; i < seconds * 20; i++)
            {
                mixture.Tick(out var changed);
                if (changed) mixture.ReleaseGas(ref volume, out _);
            }

            return mixture;
        }

        [Test]
        public void Bleach_StaysTheSameInItsJar()
        {
            var mixture = Wait(Find("bleach").CreateMixture(), 60, out var volume);
            Assert.AreEqual(1, volume, 0.02f);
            Assert.AreEqual(0.7f, mixture.GetMoles(Molecules.Hypochlorite), 0.01f);
            Assert.AreEqual(298.15f, mixture.GetTemperature(), 1);
            Assert.IsTrue(mixture.TryGetPH(out var ph));
            Assert.That(ph, Is.InRange(11, 13));
        }

        [Test]
        public void Bleach_WithAnAcid_GivesChlorine()
        {
            var mixture = Find("bleach").CreateMixture();
            mixture.AddMoles(Molecules.Proton, 1.5f, out _);
            mixture.AddMoles(Molecules.Chloride, 1.5f, out _);
            for (var i = 0; i < 200; i++) mixture.Tick(out _);
            Assert.Greater(mixture.GetMoles(Molecules.Chlorine), 0.3f);
        }

        [Test]
        public void Salts_DissolveIntoTheirIons()
        {
            //Note: the salt makes the liquid a few percent larger, so this counts moles
            float Dissolve(Molecule salt, Molecule ion, out Mixture mixture)
            {
                mixture = Mixture.Pure(Molecules.Water);
                mixture.AddMoles(salt, 0.1f, out _);
                Wait(mixture, 20, out var volume);
                return mixture.GetMoles(ion) * volume;
            }

            Assert.AreEqual(0.2f, Dissolve(Molecules.AluminumSulfate, Molecules.AluminumIon, out _), 0.005f);
            Assert.AreEqual(0.1f, Dissolve(Molecules.AluminumTrichloride, Molecules.AluminumIon, out _), 0.005f);
            Assert.AreEqual(0.1f, Dissolve(Molecules.PotassiumBromide, Molecules.Bromide, out _), 0.005f);
            Assert.AreEqual(0.1f, Dissolve(Molecules.NickelSulfate, Molecules.NickelIon, out var nickel), 0.005f);
            var color = nickel.GetLiquidColor();
            Assert.Greater(color.g, color.r + 0.1f, "nickel is green");
        }

        [Test]
        public void EveryOtherSubstance_HasAPlaceInTheStoreroom()
        {
            //Note: the storeroom has this many places
            Assert.LessOrEqual(SubstanceTests.GetAll().Count - SubstanceCatalog.CommonCount, 39);
        }
    }
}
