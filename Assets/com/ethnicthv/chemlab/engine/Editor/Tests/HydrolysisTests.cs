using System.Linq;
using com.ethnicthv.chemlab.engine.equation;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;
using NUnit.Framework;

namespace com.ethnicthv.chemlab.engine.tests
{
    public class HydrolysisTests
    {
        // Calculated from the constant and 0.1 moles in a liter
        [TestCase("iron_III_chloride", 1.65f)]
        [TestCase("aluminum_chloride", 2.99f)]
        [TestCase("chromium_III_chloride", 2.31f)]
        [TestCase("magnesium_chloride", 7)]
        public void Salt_MakesWaterSour(string salt, float expected)
        {
            var solid = salt == "magnesium_chloride" ? SaltCatalog.Get(Molecules.MagnesiumIon, Molecules.Chloride) : Molecule.GetMolecule(salt);
            var bottle = new Bottle((solid, 0.1f)).Wait(120);
            Assert.IsTrue(bottle.Mixture.TryGetPH(out var ph));
            Assert.AreEqual(expected, ph, 0.05f);
            Assert.AreEqual(0, bottle.TotalCharge(), 0.001f);
        }

        // It would be cloudy in reality too, but only after a long time. Here it stays clear
        [TestCase("iron_III_chloride", 298)]
        [TestCase("aluminum_chloride", 365)]
        public void Salt_StaysClearWithoutABase(string salt, float kelvins)
        {
            var bottle = new Bottle((Molecule.GetMolecule(salt), 0.1f)) { Temperature = kelvins }.Wait(120);
            Assert.AreEqual(0, bottle.Moles(Molecules.IronTrihydroxide) +
                               bottle.Moles(SaltCatalog.Get(Molecules.AluminumIon, Molecules.Hydroxide)), 1E-5f);
        }

        [TestCase("iron_III_ion", 0.3f)]
        [TestCase("iron_III_ion", 1)]
        [TestCase("aluminum_ion", 0.3f)]
        [TestCase("chromium_III_ion", 0.3f)]
        public void Base_MakesTheWholeHydroxide(string metal, float hydroxide)
        {
            var ion = Molecule.GetMolecule(metal);
            var bottle = new Bottle((ion, 0.1f), (Molecules.Chloride, 0.3f), (Molecules.SodiumIon, hydroxide), (Molecules.Hydroxide, hydroxide)).Wait(60);
            Assert.AreEqual(0.1f, bottle.Moles(SaltCatalog.Get(ion, Molecules.Hydroxide)), 0.003f);
            Assert.AreEqual(0, bottle.TotalCharge(), 0.001f);
        }

        private static readonly Molecule AluminumHydroxide = SaltCatalog.Get(Molecules.AluminumIon, Molecules.Hydroxide);

        // Three hydroxides for each metal ion, whatever gives them
        [TestCase(0.03f)]
        [TestCase(0.15f)]
        [TestCase(0.27f)]
        public void TooLittleBase_MakesAThirdOfItSolid(float hydroxide)
        {
            var bottle = new Bottle((Molecules.Iron3Ion, 0.1f), (Molecules.Chloride, 0.3f), (Molecules.SodiumIon, hydroxide),
                (Molecules.Hydroxide, hydroxide)).Wait(60);
            Assert.AreEqual(hydroxide / 3, bottle.Moles(Molecules.IronTrihydroxide), 0.002f);
            Assert.AreEqual(0, bottle.TotalCharge(), 0.001f);
        }

        [Test]
        public void AluminumAndSulfide_MakeHydroxideAndGas()
        {
            var bottle = new Bottle((Molecules.AluminumIon, 0.1f), (Molecules.Chloride, 0.3f), (Molecules.SodiumIon, 0.3f), (Molecules.Sulfide, 0.15f)).Wait(60);
            Assert.AreEqual(0.1f, bottle.Moles(AluminumHydroxide), 0.005f);
            Assert.Less(bottle.Moles(Molecules.Hydrogensulfide), 0.01f);
        }

        [Test]
        public void Acetate_LeavesIronInTheWater()
        {
            var bottle = new Bottle((Molecules.Iron3Ion, 0.05f), (Molecules.Chloride, 0.15f), (Molecules.SodiumIon, 0.15f), (Molecules.Acetate, 0.15f)).Wait(60);
            Assert.AreEqual(0, bottle.Moles(Molecules.IronTrihydroxide), 1E-5f);
        }

        [Test]
        public void Acid_DissolvesTheHydroxide()
        {
            var bottle = new Bottle((Molecules.IronTrihydroxide, 0.05f), (Molecules.Proton, 0.3f), (Molecules.Chloride, 0.3f)).Wait(300);
            Assert.AreEqual(0, bottle.Moles(Molecules.IronTrihydroxide), 1E-4f);
            Assert.AreEqual(0, bottle.TotalCharge(), 0.001f);
        }

        [Test]
        public void SourSalt_DissolvesMagnesium()
        {
            var bottle = new Bottle((Molecules.Magnesium, 0.01f), (Molecule.GetMolecule("aluminum_chloride"), 0.5f)).Wait(600, 0.1f);
            Assert.Greater(bottle.Gas(Molecules.Hydrogen), 0.001f);
        }

        [TestCase("aluminum_chloride")]
        [TestCase("iron_III_chloride")]
        public void SourSalt_ComesToRest_AndDoesNotWriteAnEquation(string salt)
        {
            var bottle = new Bottle((Molecule.GetMolecule(salt), 0.1f));
            var journal = bottle.Mixture.Journal = new ReactionJournal();
            for (var i = 0; i < 600; i++)
            {
                journal.Advance();
                bottle.Wait(0.05f);
                Assert.IsEmpty(EquationWriter.Write(journal, bottle.Mixture).Select(equation => equation.Plain));
            }

            bottle.Wait(120);
            Assert.IsTrue(bottle.Mixture.IsAtEquilibrium());
        }

        [TestCase("aluminum_chloride", "aluminum_hydroxide_ion", 0.1f)]
        [TestCase("iron_III_chloride", "iron_III_hydroxide_ion", 0.1f)]
        public void DrySalt_LeavesNoIons(string salt, string ion, float moles)
        {
            var bottle = new Bottle(5, new[] { (Molecule.GetMolecule(salt), moles) }) { Temperature = 390 }.Wait(600);
            var content = string.Join(", ", bottle.Mixture.GetMolecules().Select(molecule => molecule.GetFullID() + " " + bottle.Moles(molecule)));
            Assert.Less(bottle.Moles(Molecule.GetMolecule(ion)), 0.0001f, content);
            Assert.Less(bottle.Moles(Molecules.Proton), 0.0001f, content);
            Assert.AreEqual(0, bottle.TotalCharge(), 0.0005f, content);
        }

        [Test]
        public void Iron_MakesCarbonateFizz()
        {
            var bottle = new Bottle((Molecules.Iron3Ion, 0.1f), (Molecules.Chloride, 0.3f), (Molecules.SodiumHydrogencarbonate, 0.3f)).Wait(120);
            Assert.AreEqual(0.1f, bottle.Moles(Molecules.IronTrihydroxide), 0.01f);
            Assert.Greater(bottle.Gas(Molecules.CarbonDioxide), 0.2f);
        }
    }
}
