using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.api.element;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;
using com.ethnicthv.chemlab.engine.reaction;
using NUnit.Framework;

namespace com.ethnicthv.chemlab.engine.tests
{
    public class OrganicReactionTests
    {
        private static Molecule Read(string code) => Bottle.Read(code.Contains(":") ? code : "linear:" + code);

        /// <summary> How fast something goes away, for each second and mole of it </summary>
        private static double FindSpeed(Bottle bottle, Molecule molecule, float seconds, float step)
        {
            var before = bottle.Moles(molecule);
            bottle.Wait(seconds, step);
            return Math.Log(before / bottle.Moles(molecule)) / seconds;
        }

        // The half-lives and rates of Mabey and Mill (1978), at 25 degrees
        [TestCase("CC(=O)OCC", 1.097E-4, 2000, TestName = "Ethyl acetate in acid")]
        [TestCase("CC(=O)OC(C)C", 0.6E-4, 2000, TestName = "Isopropyl acetate in acid")]
        [TestCase("CC(C)(C)Cl", 3.02E-2, 20, 0.01f, TestName = "Tert-butyl chloride")]
        [TestCase("CCBr", 2.64E-7, 500000, TestName = "Ethyl bromide")]
        [TestCase("CC(=O)N", 8.36E-6, 20000, TestName = "Acetamide in acid")]
        [TestCase("CC(=O)OC(=O)C", 2.6E-3, 200, TestName = "Acetic anhydride")]
        public void InAcid_IsAsFastAsMeasured(string code, double expected, float seconds, float acid = 1)
        {
            var molecule = Read(code);
            var bottle = new Bottle((molecule, 0.01f), (Molecules.Proton, acid), (Molecules.Chloride, acid));
            var speed = FindSpeed(bottle, molecule, seconds, seconds / 1000);
            Assert.AreEqual(expected, speed, expected * 0.08);
        }

        [TestCase("CC(=O)OCC", 0.1077, 10, TestName = "Ethyl acetate in a base")]
        [TestCase("CC(=O)OC(C)(C)C", 0.0015, 100, TestName = "Tert-butyl acetate in a base")]
        [TestCase("CC(=O)N", 4.71E-5, 5000, TestName = "Acetamide in a base")]
        [TestCase("CI", 6.47E-5, 1000, TestName = "Methyl iodide in a base")]
        public void InBase_IsAsFastAsMeasured(string code, double expected, float seconds)
        {
            var molecule = Read(code);
            var bottle = new Bottle((molecule, 0.01f), (Molecules.SodiumIon, 1), (Molecules.Hydroxide, 1));
            var gone = FindSpeed(bottle, molecule, seconds, seconds / 1000);
            Assert.AreEqual(expected, gone, expected * 0.08);
        }

        [Test]
        public void SlowReaction_IsNotForgotten()
        {
            var bromide = Read("CCBr");
            var bottle = new Bottle((bromide, 1));
            bottle.Wait(600);
            Assert.AreEqual(2.64E-7 * 600, bottle.Moles(Molecules.Bromide), 2.64E-7 * 600 * 0.15);
            Assert.AreEqual(1, bottle.Moles(bromide) + bottle.Moles(Molecules.Bromide), 1E-4);
            Assert.IsFalse(bottle.Mixture.IsAtEquilibrium());
        }

        [TestCase(8, 8, 0.667f)]
        [TestCase(4, 12, 0.90f)]
        public void Esterification_StopsAtTheKnownEquilibrium(float acid, float alcohol, float part)
        {
            var bottle = new Bottle(0, new[] { (Molecules.AceticAcid, acid), (Molecules.Ethanol, alcohol), (Molecules.SulfuricAcid, 0.2f) })
                { Temperature = 340 };
            bottle.Wait(40000, 5);
            Assert.AreEqual(part * acid, bottle.Moles(Molecules.EthylAcetate), 0.05f * acid);
        }

        [Test]
        public void Ester_WithoutAnAcid_StaysForYears()
        {
            var bottle = new Bottle((Molecules.EthylAcetate, 0.5f)).WaitHours(24);
            Assert.AreEqual(0.5f, bottle.All(Molecules.EthylAcetate), 0.01f);
        }

        [Test]
        public void Saponification_OfAFat_GivesGlycerolAndSoap()
        {
            // With shorter chains, as a molecule has less than 100 atoms
            var fat = Read("CCCCCC(=O)OCC(OC(=O)CCCCC)COC(=O)CCCCC");
            var bottle = new Bottle((fat, 0.1f), (Molecules.SodiumIon, 1), (Molecules.Hydroxide, 1)) { Temperature = 350 };
            bottle.Wait(3000, 1);
            Assert.AreEqual(0.1f, bottle.Moles(Read("OCC(O)CO")), 0.005f);
            Assert.AreEqual(0.3f, bottle.Moles(OrganicAcids.FindBase(Read("CCCCCC(=O)O"))), 0.01f);
            Assert.AreEqual(0.7f, bottle.Moles(Molecules.Hydroxide), 0.02f);
            Assert.AreEqual(0, bottle.TotalCharge(), 0.01f);
        }

        [Test]
        public void SalicylicAcid_WithAceticAnhydride_GivesAspirin()
        {
            var salicylic = Read("benzene:C(=O)OH,OH");
            var bottle = new Bottle(0, new[] { (salicylic, 1f), (Read("CC(=O)OC(=O)C"), 5f), (Molecules.SulfuricAcid, 0.2f) })
                { Temperature = 330 };
            bottle.Wait(1800, 0.5f);
            Assert.Greater(bottle.Moles(Read("benzene:C(=O)OH,OC(=O)C")), 0.7f);
        }

        [Test]
        public void AcetylChloride_WithAmmonia_GivesAcetamide()
        {
            var chloride = Read("CC(=O)Cl");
            var bottle = new Bottle((Molecules.Ammonia, 3), (chloride, 0.5f)).Wait(20);
            Assert.AreEqual(0, bottle.Moles(chloride), 0.001f);
            Assert.Greater(bottle.Moles(Read("CC(=O)N")), 0.4f);
            Assert.AreEqual(0.5f, bottle.Moles(Molecules.Chloride), 0.01f);
        }

        [Test]
        public void BromineWater_LosesItsColorWithAnAlkene()
        {
            var cyclohexene = Read("C1=CCCCC1");
            var bottle = new Bottle((Molecules.Bromine, 0.05f), (cyclohexene, 0.1f)).Wait(1);
            Assert.AreEqual(0, bottle.Moles(Molecules.Bromine), 0.0005f);
            Assert.AreEqual(0.05f, bottle.Moles(Read("C1(Br)C(Br)CCCC1")), 0.001f);

            var hexane = Read("CCCCCC");
            bottle = new Bottle((Molecules.Bromine, 0.05f), (hexane, 0.1f)).Wait(5);
            Assert.AreEqual(0.05f, bottle.All(Molecules.Bromine), 0.001f);
        }

        // On a benzene ring, a double bond, or with two on one carbon
        [TestCase("benzene:Cl")]
        [TestCase("C=CCl")]
        [TestCase("ClC(Cl)Cl")]
        [TestCase("CCF")]
        public void HalideThatIsHeldTightly_Stays(string code)
        {
            var halide = Read(code);
            var bottle = new Bottle((halide, 0.1f), (Molecules.SodiumIon, 1), (Molecules.Hydroxide, 1)) { Temperature = 280 };
            bottle.WaitHours(1);
            Assert.AreEqual(0.1f, bottle.All(halide), 0.0001f);
        }

        // Published pKa, and how far the estimate can be off
        [TestCase("CCC(=O)O", 4.87, 0.3)]
        [TestCase("OC=O", 3.75, 0.1)]
        [TestCase("ClCC(=O)O", 2.87, 0.1)]
        [TestCase("ClC(Cl)(Cl)C(=O)O", 0.66, 0.1)]
        [TestCase("CC(O)C(=O)O", 3.86, 0.2)]
        [TestCase("benzene:OH,,,N^1(=O)O^-1", 7.15, 0.3)]
        [TestCase("benzene:C(=O)OH,,,N^1(=O)O^-1", 3.44, 0.3)]
        public void Acid_HasAboutThePublishedStrength(string code, double expected, double tolerance)
        {
            var acid = Read(code);
            var pair = OrganicAcids.AddTo(AcidPair.All, new[] { acid }).Single(entry => entry.Acid == acid);
            Assert.AreEqual(expected, -Math.Log10(pair.GetConstant(298.15)), tolerance);
            Assert.AreEqual(-1, pair.Base.GetCharge());
        }

        [TestCase("CN", 10.6, 0.3)]
        [TestCase("CNC", 10.7, 0.4)]
        [TestCase("CCN(CC)CC", 10.7, 1)]
        public void Amine_IsAWeakBase(string code, double expected, double tolerance)
        {
            var amine = Read(code);
            var bottle = new Bottle((amine, 0.1f)) { Temperature = 270 }.Wait(1);
            var pair = OrganicAcids.AddTo(AcidPair.All, new[] { amine }).Single(entry => entry.Base == amine);
            Assert.AreEqual(expected, -Math.Log10(pair.GetConstant(298.15)), tolerance);
            Assert.IsTrue(bottle.Mixture.TryGetPH(out var ph));
            Assert.Greater(ph, 11);
        }

        [Test]
        public void AcidWithThreeGroups_GivesItsProtonsOneByOne()
        {
            var citric = Read("OC(=O)CC(O)(C(=O)O)CC(=O)O");
            var bottle = new Bottle((citric, 0.1f)).Wait(1);
            Assert.IsTrue(bottle.Mixture.TryGetPH(out var ph));
            Assert.That(ph, Is.InRange(1.8f, 3.2f));

            bottle.Add(Molecules.SodiumIon, 0.35f);
            bottle.Add(Molecules.Hydroxide, 0.35f);
            bottle.Wait(1);
            Assert.AreEqual(0, bottle.Moles(citric), 0.001f);
            Assert.AreEqual(0, bottle.TotalCharge(), 0.002f);
            Assert.AreEqual(0.05f, bottle.Moles(Molecules.Hydroxide), 0.01f);
        }

        [Test]
        public void Polyester_DoesNotGrowForever()
        {
            var bottle = new Bottle(0, new[]
                { (Read("OC(=O)CCC(=O)O"), 4f), (Read("OCCO"), 4f), (Molecules.SulfuricAcid, 0.5f) }) { Temperature = 350 };
            bottle.Wait(600, 1);
            Assert.Less(bottle.Mixture.GetMolecules().Count, 60);
        }

        [Test]
        public void Reactions_KeepEveryAtom()
        {
            var bottle = new Bottle(20, new[]
            {
                (Molecules.EthylAcetate, 1f), (Read("CC(=O)OC(=O)C"), 1f), (Molecules.Ethanol, 1f), (Molecules.Aniline, 0.5f),
                (Read("CC(C)(C)Cl"), 0.5f), (Read("CCC=C"), 0.3f), (Molecules.Bromine, 0.2f)
            }) { Temperature = 265 };
            var before = CountAtoms(bottle);
            bottle.Wait(300, 0.5f);
            var after = CountAtoms(bottle);
            foreach (var (element, amount) in before)
                Assert.AreEqual(amount, after.GetValueOrDefault(element), amount * 0.005f, element.ToString());
        }

        private static Dictionary<Element, float> CountAtoms(Bottle bottle)
        {
            return bottle.Mixture.GetMolecules().SelectMany(molecule => molecule.GetAtoms()
                    .Select(atom => (Element: atom.GetElement(), Moles: bottle.All(molecule))))
                .GroupBy(entry => entry.Element).ToDictionary(group => group.Key, group => group.Sum(entry => entry.Moles));
        }
    }
}
