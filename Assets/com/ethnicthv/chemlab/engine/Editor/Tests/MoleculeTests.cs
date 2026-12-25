using System.Linq;
using com.ethnicthv.chemlab.engine.api.element;
using com.ethnicthv.chemlab.engine.api.molecule.group;
using com.ethnicthv.chemlab.engine.formula;
using com.ethnicthv.chemlab.engine.molecule;
using com.ethnicthv.chemlab.engine.molecule.group.functional;
using NUnit.Framework;

namespace com.ethnicthv.chemlab.engine.tests
{
    public class MoleculeTests
    {
        private const string Ethanol = "linear:CCOH";
        private const string PropanoicAcid = "linear:CCC(=O)OH";

        private static Molecule Build(string frownsCode)
        {
            return Molecule.Builder.Create(true).Structure(Formula.Deserialize(frownsCode)).Build();
        }

        private static float BaseBoilingPoint(Molecule molecule)
        {
            return 2.042599f * molecule.GetMass() + 178.17686f;
        }

        [Test]
        public void SpecificHeatCapacity_IsConvertedFromJoulesPerKilogram()
        {
            // 4160 J/(kg.K) * 0.018 kg/mol
            Assert.AreEqual(74.9f, Molecules.Water.GetMolarHeatCapacity(), 0.5f);
        }

        // Handbook values that were not looked up again
        [TestCase("linear:CCCCCC", 28900)]
        [TestCase("benzene:Br", 37900)]
        [TestCase("linear:CCOCC", 26500)]
        public void LatentHeat_IsNearTheOneOfAHandbook(string code, float expected)
        {
            var molecule = Molecule.Builder.Create(true).Structure(Formula.Deserialize(code)).Build();
            Assert.AreEqual(expected, molecule.GetLatentHeat(), expected * 0.15f);
        }

        [Test]
        public void EveryLiquid_NeedsARealisticHeatToBoil()
        {
            //Note: between the steam in pairs of acetic acid and the hydrogen bonds of glycerol
            foreach (var molecule in new[] { Molecules.Benzene, Molecules.AceticAcid, Molecules.Glycerol, Molecules.Nitrobenzene, Molecules.SulfuricAcid })
                Assert.That(molecule.GetLatentHeat() / molecule.GetBoilingPoint(), Is.InRange(55, 145), molecule.GetFullID());
        }

        [Test]
        public void EstimatedBoilingPoint_Alcohol_IncludesHydrogenBonding()
        {
            //Note: not a shorter one, their boiling points are known
            var pentanol = Build("linear:CCCCCO");

            Assert.AreEqual(BaseBoilingPoint(pentanol) + 34.32621f, pentanol.GetBoilingPoint(), 0.01f);
        }

        [Test]
        public void EstimatedBoilingPoint_CarboxylicAcid_IncludesHydrogenBondingAndCarbonyl()
        {
            var acid = Build(PropanoicAcid);

            Assert.AreEqual(BaseBoilingPoint(acid) + 34.32621f + 13.089986f, acid.GetBoilingPoint(), 0.01f);
        }

        [Test]
        public void Groups_Ethanol_IsAlcoholWithItsHydroxylAtoms()
        {
            var ethanol = Build(Ethanol);

            CollectionAssert.AreEquivalent(new[] { MoleculeGroup.Alcohol }, ethanol.GetGroups());
            var hydroxyl = (AlcoholFunctionalGroup)ethanol.GetAtomsInGroup(MoleculeGroup.Alcohol).First();
            Assert.AreEqual(Element.Oxygen, hydroxyl.Oxygen.GetElement());
            Assert.AreEqual(Element.Hydrogen, hydroxyl.Hydrogen.GetElement());
        }

        [Test]
        public void Groups_CarboxylicAcid_IsNotAlcohol()
        {
            var acid = Build(PropanoicAcid);

            CollectionAssert.AreEquivalent(new[] { MoleculeGroup.CarboxylicAcid }, acid.GetGroups());
        }
    }
}
