using System;
using System.Linq;
using com.ethnicthv.chemlab.engine.formula;
using NUnit.Framework;

namespace com.ethnicthv.chemlab.engine.tests
{
    public class RingClosureTests
    {
        private const string Naphthalene = "linear:C1=CC=C2C=CC=CC2=C1";
        private const string Biphenyl = "linear:C1=CC=C(C=C1)C2=CC=CC=C2";
        private const string Camphor = "linear:CC1(C)C2CCC1(C)C(=O)C2";
        private const string Cubane = "linear:C12C3C4C1C5C2C3C45";

        private static string Count(Formula formula)
        {
            return string.Join(" ", formula.GetAtoms().GroupBy(atom => atom.GetElement().ToString())
                .OrderBy(group => group.Key, StringComparer.Ordinal).Select(group => group.Key + group.Count()));
        }

        private static string DescribeBonds(Formula formula)
        {
            return string.Join(" ", formula.GetBonds().GroupBy(bond => bond.GetBondType())
                .OrderBy(group => group.Key).Select(group => group.Key + "" + group.Count() / 2));
        }

        private static string Rewrite(string code)
        {
            return ((Formula)Formula.Deserialize(code).Clone()).Serialize();
        }

        [TestCase("linear:C1CC1", "Carbon3 Hydrogen6")]
        [TestCase("linear:C1CCCCC1", "Carbon6 Hydrogen12")]
        [TestCase("linear:C1(C)(C)CCCCC1", "Carbon8 Hydrogen16")]
        [TestCase("linear:C1=CC=CC=C1", "Carbon6 Hydrogen6")]
        [TestCase("linear:C1CCCCC=1", "Carbon6 Hydrogen10")]
        [TestCase("linear:N1=CC=CC=C1", "Carbon5 Hydrogen5 Nitrogen1")]
        [TestCase("linear:O1C=CC=C1", "Carbon4 Hydrogen4 Oxygen1")]
        [TestCase(Naphthalene, "Carbon10 Hydrogen8")]
        [TestCase(Biphenyl, "Carbon12 Hydrogen10")]
        [TestCase(Camphor, "Carbon10 Hydrogen16 Oxygen1")]
        [TestCase(Cubane, "Carbon8 Hydrogen8")]
        [TestCase("benzene:C1CCCCC1", "Carbon12 Hydrogen16")]
        public void Deserialize_RingNumbers_BondTheAtomsWithTheSameNumber(string code, string expected)
        {
            Assert.AreEqual(expected, Count(Formula.Deserialize(code)));
        }

        [TestCase("linear:CCCC", "")]
        [TestCase("linear:C1CCCCC1C", "6")]
        [TestCase(Naphthalene, "6 6")]
        [TestCase(Biphenyl, "6 6")]
        [TestCase("linear:C1=CC=C2C=C3C=CC=CC3=CC2=C1", "6 6 6")]
        [TestCase("linear:C1CCC2(CC1)CCCC2", "5 6")]
        [TestCase(Camphor, "5 5")]
        [TestCase(Cubane, "4 4 4 4 4")]
        public void GetRings_FindsTheSmallestRings(string code, string expected)
        {
            var formula = Formula.Deserialize(code);

            Assert.AreEqual(expected, string.Join(" ", formula.GetRings().Select(ring => ring.Atoms.Count).OrderBy(n => n)));
            foreach (var ring in formula.GetRings())
            {
                Assert.AreEqual(ring.Atoms.Count, ring.Atoms.Distinct().Count());
                for (var i = 0; i < ring.Atoms.Count; i++)
                {
                    var next = ring.Atoms[(i + 1) % ring.Atoms.Count];
                    Assert.IsTrue(formula.GetAtomBonds(ring.Atoms[i]).Any(bond => bond.GetDestinationAtom() == next));
                }
            }
        }

        [Test]
        public void GetRings_FollowTheChangesOfTheBonds()
        {
            var formula = Formula.CreateNewChainCarbonFormula(5);
            var atoms = formula.GetAtoms();
            Assert.IsFalse(formula.IsCyclic);

            formula.AddBond(atoms[0], atoms[4]);
            Assert.AreEqual(5, formula.GetRings().Single().Atoms.Count);

            formula.RemoveBond(atoms[1], atoms[2]);
            Assert.IsFalse(formula.IsCyclic);
            Assert.AreEqual(5, formula.GetAtoms().Count);
        }

        [Test]
        public void Benzene_WrittenWithRingNumbers_IsTheSameMolecule()
        {
            Assert.AreEqual(Formula.Deserialize("benzene:C").Serialize(),
                Formula.Deserialize("linear:CC1=CC=CC=C1").Serialize());
        }

        [TestCase("linear:C1CCCCC", "never closed")]
        [TestCase("linear:C11CC", "itself")]
        [TestCase("linear:C1C1", "already bonded")]
        [TestCase("linear:C=1CCCCC#1", "two kinds of bond")]
        public void Deserialize_WrongRingNumbers_Throws(string code, string reason)
        {
            var exception = Assert.Throws<Exception>(() => Formula.Deserialize(code));

            StringAssert.Contains(reason, exception.InnerException?.Message);
        }

        [TestCase("linear:C1CC1")]
        [TestCase("linear:C1(C)(C)CCCCC1")]
        [TestCase("linear:C1CCCCC=1")]
        [TestCase("linear:N1=CC=CC=C1")]
        [TestCase("linear:C1CCCCN1^1")]
        [TestCase("linear:CC1CC=(OH)CC1")]
        [TestCase(Naphthalene)]
        [TestCase(Biphenyl)]
        [TestCase(Camphor)]
        [TestCase(Cubane)]
        [TestCase("benzene:C1CCCCC1")]
        public void Serialize_ThenDeserialize_GivesTheSameMolecule(string code)
        {
            var original = Formula.Deserialize(code);
            var rewritten = Rewrite(code);
            var copy = Formula.Deserialize(rewritten);

            Assert.AreEqual(Count(original), Count(copy), rewritten);
            Assert.AreEqual(DescribeBonds(original), DescribeBonds(copy), rewritten);
            Assert.AreEqual(original.GetAtoms().Sum(atom => atom.FormalCharge),
                copy.GetAtoms().Sum(atom => atom.FormalCharge), rewritten);
            Assert.AreEqual(rewritten, Rewrite(rewritten));
        }
    }
}
