using System.Linq;
using com.ethnicthv.chemlab.engine.api.element;
using com.ethnicthv.chemlab.engine.api.molecule.group;
using com.ethnicthv.chemlab.engine.formula;
using com.ethnicthv.chemlab.engine.molecule;
using com.ethnicthv.chemlab.engine.molecule.group.functional;
using NUnit.Framework;

namespace com.ethnicthv.chemlab.engine.tests
{
    public class FunctionalGroupTests
    {
        private static Molecule Build(string frownsCode)
        {
            return Molecule.Builder.Create(true).Structure(Formula.Deserialize("linear:" + frownsCode)).Build();
        }

        /// <summary>
        /// Every group of the molecule by name, repeated as many times as it is found.
        /// </summary>
        private static string Describe(Molecule molecule)
        {
            return string.Join(" ", molecule.GetGroups()
                .SelectMany(group => molecule.GetAtomsInGroup(group).Select(_ => group.ToString()))
                .OrderBy(name => name, System.StringComparer.Ordinal));
        }

        // The real boiling points are 249 K, 313 K, 334 K, 312 K, 316 K and 195 K
        [TestCase("CCl", false)]
        [TestCase("C(Cl)Cl", true)]
        [TestCase("ClC(Cl)Cl", true)]
        [TestCase("CCBr", true)]
        [TestCase("CI", true)]
        [TestCase("CF", false)]
        public void EstimatedBoilingPoint_Halide_GivesTheRightStateAtRoomTemperature(string frownsCode, bool isLiquid)
        {
            Assert.AreEqual(isLiquid, Build(frownsCode).GetBoilingPoint() > 298.15f);
        }

        // Hydroxyl
        [TestCase("CCOH", "Alcohol")]
        [TestCase("C(OH)COH", "Alcohol Alcohol")]
        // Carbonyl: one group for each carbonyl carbon, the most senior one
        [TestCase("CC=O", "Aldehyde")]
        [TestCase("C=O", "Aldehyde")]
        [TestCase("CC(=O)C", "Ketone")]
        [TestCase("CC(=O)OH", "CarboxylicAcid")]
        [TestCase("C(=O)OH", "CarboxylicAcid")]
        [TestCase("CC(=O)OC", "Ester")]
        [TestCase("CC(=O)OC(=O)C", "AcidAnhydride")]
        [TestCase("CC(=O)Cl", "AcylHalide")]
        [TestCase("CC(=O)N", "Amide")]
        [TestCase("CC(=O)N(C)C", "Amide")]
        [TestCase("O=C=O", "")]
        // Other hetero atoms
        [TestCase("COC", "Ether")]
        [TestCase("CN", "Amine")]
        [TestCase("CN(C)C", "Amine")]
        [TestCase("CCCl", "Halide")]
        [TestCase("ClC(Cl)Cl", "Halide Halide Halide")]
        [TestCase("CC#N", "Nitrile")]
        // Carbon to carbon
        [TestCase("CCC", "")]
        [TestCase("CC=C", "Alkene")]
        [TestCase("C=CC=C", "Alkene Alkene")]
        [TestCase("CC#C", "Alkyne")]
        // More than one kind
        [TestCase("C(OH)C(=O)OH", "Alcohol CarboxylicAcid")]
        [TestCase("C=CC(=O)C", "Alkene Ketone")]
        [TestCase("NCC(=O)OH", "Amine CarboxylicAcid")]
        // Charged atoms react in another way
        [TestCase("CC(=O)O^-1", "")]
        public void Groups_AreFound(string frownsCode, string expected)
        {
            Assert.AreEqual(expected, Describe(Build(frownsCode)));
        }

        [Test]
        public void Groups_InorganicMolecules_HaveNone()
        {
            foreach (var molecule in new[]
                     {
                         Molecules.Water, Molecules.Ammonia, Molecules.SulfuricAcid, Molecules.HydrochloricAcid,
                         Molecules.Acetate, Molecules.Oleum
                     })
            {
                Assert.AreEqual("", Describe(molecule), molecule.GetFullID());
            }
        }

        [TestCase("CCOH", 1, 2)]
        [TestCase("CC(OH)C", 2, 1)]
        [TestCase("CC(C)(OH)C", 3, 0)]
        public void Alcohol_KnowsItsDegree(string frownsCode, int degree, int carbonHydrogens)
        {
            var molecule = Build(frownsCode);

            var alcohol = (AlcoholFunctionalGroup)molecule.GetAtomsInGroup(MoleculeGroup.Alcohol).Single();

            Assert.AreEqual(degree, alcohol.Degree);
            Assert.AreEqual(carbonHydrogens, molecule.GetFormula().GetStructure()[alcohol.Carbon]
                .Count(bond => bond.GetDestinationAtom().GetElement() == Element.Hydrogen));
        }

        [Test]
        public void GetAtomsInGroup_MissingGroup_IsEmpty()
        {
            CollectionAssert.IsEmpty(Molecules.Water.GetAtomsInGroup(MoleculeGroup.Ketone));
        }

        [Test]
        public void Groups_AreKnownAsSoonAsTheMoleculeIsBuilt()
        {
            Assert.AreEqual("CarboxylicAcid", Describe(Molecules.AceticAcid));
        }

        [TestCase("C(OH)COH", 2 * 34.32621f)]
        [TestCase("ClC(Cl)CCl", -3 * 25f)]
        [TestCase("CCCCBr", -88f)]
        [TestCase("CCCC(=O)C", 13.089986f)]
        [TestCase("CC#N", 63.981052f)]
        [TestCase("CN", 34.32621f)]
        [TestCase("CN(C)C", 0f)]
        [TestCase("CCCC(=O)N", 34.32621f + 13.089986f)]
        public void EstimatedBoilingPoint_CountsEveryGroup(string frownsCode, float contribution)
        {
            var molecule = Build(frownsCode);

            Assert.AreEqual(2.042599f * molecule.GetMass() + 178.17686f + contribution, molecule.GetBoilingPoint(), 0.01f);
        }
    }
}
