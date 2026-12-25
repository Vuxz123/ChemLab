using System;
using System.Linq;
using com.ethnicthv.chemlab.engine.api.molecule.group;
using com.ethnicthv.chemlab.engine.molecule;
using NUnit.Framework;
using static com.ethnicthv.chemlab.engine.molecule.Molecules;

namespace com.ethnicthv.chemlab.engine.tests
{
    public class DiazoniumTests
    {
        private static Bottle Diazotize(Molecule amine, float temperature = 275)
        {
            return new Bottle((amine, 0.1f), (Proton, 0.3f), (Chloride, 0.3f), (SodiumIon, 0.1f), (Nitrite, 0.1f)) { Temperature = temperature };
        }

        [Test]
        public void Aniline_BecomesTheDiazoniumIonInTheCold()
        {
            var bottle = Diazotize(Aniline).Wait(300, 0.1f);
            Assert.Greater(bottle.Moles(BenzenediazoniumIon), 0.09f);
            Assert.Less(bottle.Gas(Nitrogen), 0.001f);
            Assert.AreEqual(0, bottle.TotalCharge(), 0.0005f);
        }

        // 4600 times the aniline without its proton, nitrous acid and protons, and chloride makes it far faster
        [Test]
        public void Chloride_MakesItFaster()
        {
            float Make(Molecule ion)
            {
                var bottle = new Bottle((Aniline, 0.01f), (Proton, 0.2f), (ion, 0.2f), (SodiumIon, 0.01f), (Nitrite, 0.01f)) { Temperature = 298.15f };
                return bottle.Wait(10).Moles(BenzenediazoniumIon);
            }

            var alone = Make(Nitrate);
            Assert.AreEqual(4600 * 2.51E-5 * 0.01 * 0.01 * 10, alone, 2E-5);
            Assert.Greater(Make(Chloride), 20 * alone);
        }

        // Published at 25 degrees. The energy gives about half an hour for half of it at 40 degrees, as in
        // https://diverdi.colostate.edu/C372/experiments/kinetics%20of%20decomposition/references/j_chem_ed_1970_v47_p779.pdf
        [TestCase(298.15f, 6 * 3600, 0.5, 0.03)]
        [TestCase(313.15f, 1800, 0.5, 0.12)]
        public void DiazoniumIon_BreaksUpAsMeasured(float temperature, int seconds, double left, double tolerance)
        {
            var bottle = new Bottle((BenzenediazoniumIon, 0.1f), (Proton, 0.2f), (Chloride, 0.3f)) { Temperature = temperature };
            bottle.Wait(seconds, seconds / 2000f);
            Assert.AreEqual(left, bottle.Moles(BenzenediazoniumIon) / 0.1, tolerance);
            Assert.AreEqual(0.1f - bottle.Moles(BenzenediazoniumIon), bottle.All(Phenol), 0.001f);
            Assert.AreEqual(0.1f - bottle.Moles(BenzenediazoniumIon), bottle.All(Nitrogen), 0.001f);
        }

        [Test]
        public void Naphthol_MakesTheRedDyeInABase()
        {
            var bottle = new Bottle((BenzenediazoniumIon, 0.02f), (Chloride, 0.02f), (Naphthol, 0.02f), (SodiumIon, 0.1f), (Hydroxide, 0.1f)).Wait(20);
            Assert.AreEqual(0.02f, bottle.Moles(SudanI), 0.0005f);
            var color = bottle.Mixture.GetLiquidColor();
            Assert.Greater(color.r, color.b + 0.3f);
            Assert.AreEqual(0, bottle.TotalCharge(), 0.0005f);
        }

        [Test]
        public void Phenol_MakesTheYellowDye()
        {
            var bottle = new Bottle((BenzenediazoniumIon, 0.02f), (Chloride, 0.02f), (Phenol, 0.03f), (SodiumIon, 0.1f), (Hydroxide, 0.1f)).Wait(20);
            Assert.Less(bottle.Moles(BenzenediazoniumIon), 0.0005f);
            var dyes = bottle.Mixture.GetMolecules().Where(molecule => molecule.IsDye).ToList();
            Assert.AreEqual(0.02f, dyes.Sum(bottle.Moles), 0.001f);
            Assert.IsTrue(dyes.Any(dye => dye.GetCharge() == -1), "the base takes its proton");

            bottle.Add(Proton, 0.2f);
            bottle.Add(Chloride, 0.2f);
            bottle.Wait(5);
            Assert.AreEqual(0.02f, bottle.All(HydroxyAzobenzene), 0.001f);
        }

        [Test]
        public void Phenol_MakesNoDyeInAnAcid()
        {
            var bottle = new Bottle((BenzenediazoniumIon, 0.02f), (Chloride, 0.22f), (Phenol, 0.03f), (Proton, 0.2f)) { Temperature = 275 }.Wait(60);
            Assert.Greater(bottle.Moles(BenzenediazoniumIon), 0.0195f);
        }

        // Sulfanilic acid and dimethylaniline make methyl orange
        [Test]
        public void OtherRings_MakeDyesToo()
        {
            var amine = Bottle.Read("linear:CN(C)C1=CC=CC=C1");
            var bottle = Diazotize(Bottle.Read("benzene:N,,,S(=O)(=O)O^-1")).Wait(1200, 0.2f);
            Assert.IsTrue(bottle.Mixture.GetMolecules().Any(molecule => molecule.GetAtomsInGroup(MoleculeGroup.Diazonium).Count == 1));
            bottle.Add(amine, 0.1f);
            bottle.Add(SodiumIon, 0.2f);
            bottle.Add(Acetate, 0.2f);
            bottle.Wait(600, 0.1f);
            var dyes = bottle.Mixture.GetMolecules().Where(molecule => molecule.IsDye).ToList();
            TestContext.WriteLine(string.Join(", ", dyes.Select(dye => dye.GetFormula().Serialize() + " " + bottle.Moles(dye))));
            Assert.Greater(dyes.Sum(bottle.Moles), 0.01f);
        }

        [Test]
        public void Diazonium_IsAGroup()
        {
            Assert.AreEqual(1, BenzenediazoniumIon.GetAtomsInGroup(MoleculeGroup.Diazonium).Count);
            Assert.AreEqual(1, BenzenediazoniumIon.GetCharge());
            Assert.AreEqual(0, Anilinium.GetAtomsInGroup(MoleculeGroup.Diazonium).Count);
            Assert.IsTrue(HydroxyAzobenzene.IsDye && SudanI.IsDye);
            Assert.IsFalse(Aniline.IsDye);
        }

        // Nitric oxide holds 1.9 millimoles in a liter, and the constant is 440
        [Test]
        public void Iron2_HoldsNitricOxideAndIsBrown()
        {
            var bottle = new Bottle((Iron2Ion, 0.1f), (Sulfate, 0.1f));
            for (var i = 0; i < 400; i++)
            {
                bottle.Add(NitricOxide, 0.003f);
                bottle.Wait(0.05f);
            }

            var part = bottle.Moles(IronNitrosylIon) / 0.1f;
            Assert.AreEqual(0.0019 * 438 / (1 + 0.0019 * 438), part, 0.04);
            var color = bottle.Mixture.GetLiquidColor();
            Assert.Greater(color.r, color.b + 0.1f);

            bottle.Temperature = 370;
            bottle.Wait(20);
            Assert.Less(bottle.Moles(IronNitrosylIon), 0.01f);
        }

        [Test]
        public void Nitrate_MakesTheBrownIonWithSulfuricAcid()
        {
            Bottle Mix(float nitrate) => new Bottle(35, new[]
            {
                (Iron2Ion, 0.3f), (Sulfate, 0.3f), (SodiumIon, nitrate), (Nitrate, nitrate), (SulfuricAcid, 6f)
            }).Wait(60);
            var bottle = Mix(0.1f);
            TestContext.WriteLine(bottle.Moles(IronNitrosylIon) + " with protons " + bottle.Moles(Proton));
            Assert.Greater(bottle.Moles(IronNitrosylIon), 0.003f);
            Assert.AreEqual(0, Mix(0).Moles(IronNitrosylIon));
            Assert.AreEqual(0, bottle.TotalCharge(), 0.005f);
        }
    }
}
