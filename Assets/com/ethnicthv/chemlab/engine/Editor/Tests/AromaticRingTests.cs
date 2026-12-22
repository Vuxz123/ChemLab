using System;
using System.Linq;
using com.ethnicthv.chemlab.engine.formula;
using com.ethnicthv.chemlab.engine.molecule;
using NUnit.Framework;

namespace com.ethnicthv.chemlab.engine.tests
{
    public class AromaticRingTests
    {
        [TestCase("linear:C1=CC=CC=C1", 1, TestName = "Benzene")]
        [TestCase("linear:N1=CC=CC=C1", 1, TestName = "Pyridine")]
        [TestCase("linear:N1C=CC=C1", 1, TestName = "Pyrrole")]
        [TestCase("linear:O1C=CC=C1", 1, TestName = "Furan")]
        [TestCase("linear:S1C=CC=C1", 1, TestName = "Thiophene")]
        [TestCase("linear:N1C=NC=C1", 1, TestName = "Imidazole")]
        [TestCase("linear:C1^-1C=CC=C1", 1, TestName = "Cyclopentadienyl anion")]
        [TestCase("linear:C1^1C=CC=CC=C1", 1, TestName = "Tropylium cation")]
        [TestCase("linear:C1=CC=C2C=CC=CC2=C1", 2, TestName = "Naphthalene")]
        [TestCase("linear:C1=CC=C2C=C3C=CC=CC3=CC2=C1", 3, TestName = "Anthracene")]
        [TestCase("linear:C1=CC2=CC=CC=CC2=C1", 2, TestName = "Azulene")]
        [TestCase("linear:C1=CC=C2C(=C1)C=CN2", 2, TestName = "Indole")]
        [TestCase("linear:C1=CC2=CNC=C2C=C1", 2, TestName = "Isoindole")]
        [TestCase("linear:C1=CC=C(C=C1)C2=CC=CC=C2", 2, TestName = "Biphenyl")]
        [TestCase("linear:C1=CC=C2C(=C1)C3=CC=CC=C32", 2, TestName = "Biphenylene, not its square")]
        [TestCase("linear:C1CCC2=CC=CC=C2C1", 1, TestName = "Tetralin, only one ring")]
        [TestCase("linear:C1CCCCC1", 0, TestName = "Cyclohexane")]
        [TestCase("linear:C1=CCCCC1", 0, TestName = "Cyclohexene")]
        [TestCase("linear:C1=CCC=C1", 0, TestName = "Cyclopentadiene")]
        [TestCase("linear:C1=CC=C1", 0, TestName = "Cyclobutadiene, 4 electrons")]
        [TestCase("linear:C1=CC=CC=CC=C1", 0, TestName = "Cyclooctatetraene, 8 electrons")]
        [TestCase("linear:O=C1C=CC(=O)C=C1", 0, TestName = "Benzoquinone")]
        [TestCase("linear:C1=CC2=CCCC=C2C=C1", 0, TestName = "Double bonds that leave the ring")]
        [TestCase("linear:S1SS1", 0, TestName = "No double bond")]
        public void IsAromatic_FollowsTheRuleOf4NPlus2(string code, int expected)
        {
            Assert.AreEqual(expected, Formula.Deserialize(code).GetRings().Count(ring => ring.IsAromatic));
        }

        [TestCase("linear:N1=CC=CC=C1", "Aromatic")]
        [TestCase("linear:N1C=CC=C1", "Aromatic")]
        [TestCase("linear:O1C=CC=C1", "Aromatic")]
        [TestCase("linear:C1CCOC1", "Ether")]
        [TestCase("linear:C1CCNC1", "Amine")]
        [TestCase("linear:C1=CC=C2C=CC=CC2=C1", "Aromatic Aromatic")]
        [TestCase("linear:C1=CC=C2C=C(OH)C=CC2=C1", "Aromatic Aromatic Phenol")]
        [TestCase("linear:O=C1C=CC(=O)C=C1", "Alkene Alkene Ketone Ketone")]
        [TestCase("linear:C1=CCCCC1", "Alkene")]
        public void Groups_OfRings(string code, string expected)
        {
            var molecule = Molecule.Builder.Create(true).Structure(Formula.Deserialize(code)).Build();

            Assert.AreEqual(expected, string.Join(" ", molecule.GetGroups()
                .SelectMany(group => molecule.GetAtomsInGroup(group).Select(_ => group.ToString()))
                .OrderBy(name => name, StringComparer.Ordinal)));
        }
    }
}
