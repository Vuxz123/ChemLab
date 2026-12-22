using System.Linq;
using com.ethnicthv.chemlab.engine.api.element;
using com.ethnicthv.chemlab.engine.api.molecule.group;
using com.ethnicthv.chemlab.engine.formula;
using com.ethnicthv.chemlab.engine.molecule;
using com.ethnicthv.chemlab.engine.molecule.group;
using com.ethnicthv.chemlab.engine.molecule.group.detector;
using com.ethnicthv.chemlab.engine.molecule.group.functional;
using NUnit.Framework;

namespace com.ethnicthv.chemlab.engine.tests
{
    public class MoleculeTests
    {
        private const string Ethanol = "linear:CCOH";
        private const string DimethylEther = "linear:COC";
        private const string PropanoicAcid = "linear:CCC(=O)OH";
        private const string MethylAcetate = "linear:CC(=O)OC";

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

        [Test]
        public void EstimatedBoilingPoint_Alcohol_IncludesHydrogenBonding()
        {
            var ethanol = Build(Ethanol);

            Assert.AreEqual(BaseBoilingPoint(ethanol) + 34.32621f, ethanol.GetBoilingPoint(), 0.01f);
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
        public void Groups_DetectorRegisteredAgain_IsStillFoundOnce()
        {
            GroupDetectingProgram.Instance.RegisterDetector(new AlcoholGroupDetector());

            GroupDetectingProgram.Instance.CheckMolecule(Build(Ethanol), out var groups);

            CollectionAssert.AreEqual(new[] { MoleculeGroup.Alcohol }, groups);
        }

        [Test]
        public void Groups_CarboxylicAcid_IsNotAlcohol()
        {
            var acid = Build(PropanoicAcid);

            CollectionAssert.AreEquivalent(new[] { MoleculeGroup.CarboxylicAcid }, acid.GetGroups());
        }

        [Test]
        public void Groups_Water_HasNone()
        {
            GroupDetectingProgram.Instance.CheckMolecule(Molecules.Water, out var groups);

            CollectionAssert.IsEmpty(groups);
        }

        [TestCase(DimethylEther)]
        [TestCase(MethylAcetate)]
        public void Groups_OxygenBetweenTwoCarbons_IsNeitherAlcoholNorAcid(string frownsCode)
        {
            CollectionAssert.IsEmpty(Build(frownsCode).GetGroups());
        }
    }
}
