using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.api.atom;
using com.ethnicthv.chemlab.engine.api.element;
using com.ethnicthv.chemlab.engine.formula;
using NUnit.Framework;

namespace com.ethnicthv.chemlab.engine.tests
{
    public class CanonicalCodeTests
    {
        private static string Code(string code)
        {
            return Formula.Deserialize(code).Serialize();
        }

        /// <summary>
        /// The same atoms and bonds, added in another order.
        /// </summary>
        private static Formula Shuffle(Formula formula, Random random)
        {
            var atoms = formula.GetAtoms().OrderBy(_ => random.Next()).ToList();
            var bonds = formula.GetBonds().OrderBy(_ => random.Next()).ToList();

            var shuffled = Formula.CreateNewFormula(atoms[0]);
            var added = new HashSet<Atom> { atoms[0] };
            var usedBonds = new HashSet<(Atom, Atom)>();
            while (added.Count < atoms.Count)
            {
                var bond = bonds.First(b => added.Contains(b.GetSourceAtom()) && !added.Contains(b.GetDestinationAtom()));
                shuffled.MoveToAtom(bond.GetSourceAtom()).AddAtom(bond.GetDestinationAtom(), bond.GetBondType());
                added.Add(bond.GetDestinationAtom());
                usedBonds.Add((bond.GetSourceAtom(), bond.GetDestinationAtom()));
            }

            foreach (var bond in bonds)
            {
                var (first, second) = (bond.GetSourceAtom(), bond.GetDestinationAtom());
                if (usedBonds.Contains((first, second)) || usedBonds.Contains((second, first))) continue;
                shuffled.AddBond(first, second, bond.GetBondType());
                usedBonds.Add((first, second));
            }

            return shuffled;
        }

        [TestCase("linear:HH")]
        [TestCase("linear:HOH")]
        [TestCase("linear:CC(=O)OH")]
        [TestCase("linear:CC~(~O^-0.5)O^-0.5")]
        [TestCase("linear:HOS(=O)(=O)OS(=O)(=O)OH")]
        [TestCase("linear:CC(C)(CC=C)CC(N)C(=O)OH")]
        [TestCase("linear:CC(CC(C)C)CC(CC(C)C)CC")]
        [TestCase("benzene:CC(C)(C)CO,,C(=O)N")]
        [TestCase("benzene:C,OH")]
        [TestCase("linear:CC1CCCCC1OH")]
        [TestCase("linear:C1CCCCN1^1")]
        [TestCase("linear:N1=CC=CC=C1C")]
        [TestCase("linear:C1=CC=C2C=CC=CC2=C1")]
        [TestCase("linear:C1=CC2=CC=CC=CC2=C1")]
        [TestCase("linear:C1=CC=C(C=C1)C2=CC=CC=C2")]
        [TestCase("linear:CC1(C)C2CCC1(C)C(=O)C2")]
        [TestCase("linear:C12C3C4C1C5C2C3C45")]
        [TestCase("linear:C1CC1C(C)(C)CC2CC2")]
        [TestCase("linear:CN1C=NC2=C1C(=O)N(C)C(=O)N2C")]
        public void Serialize_AtomsInAnyOrder_GivesTheSameCode(string code)
        {
            var original = Formula.Deserialize(code);
            var expected = original.Serialize();
            var random = new Random(1);
            for (var i = 0; i < 20; i++)
            {
                Assert.AreEqual(expected, Shuffle(original, random).Serialize());
            }

            Assert.AreEqual(expected, Code(expected), "read again");
        }

        [TestCase("linear:CCOH", "linear:OCC")]
        [TestCase("linear:CC(=O)OH", "linear:OC(=O)C")]
        [TestCase("linear:HOH", "linear:O")]
        [TestCase("linear:C=(Cl)C", "linear:ClC=C")]
        [TestCase("linear:C#CC=CCOH", "linear:OCC=CC#C")]
        [TestCase("linear:N^1", "linear:N^1(H)(H)(H)H")]
        public void Serialize_ChainWrittenInAnotherWay_GivesTheSameCode(string first, string second)
        {
            Assert.AreEqual(Code(first), Code(second));
        }

        [TestCase("linear:HH", "linear:HH")]
        [TestCase("linear:HOH", "linear:O")]
        [TestCase("linear:OCC", "linear:CCO")]
        [TestCase("linear:OC(=O)C", "linear:CC(=O)O")]
        [TestCase("benzene:,,C(=O)OH", "benzene:C(=O)O")]
        public void Serialize_WritesAReadableCode(string code, string expected)
        {
            Assert.AreEqual(expected, Code(code));
        }

        [Test]
        public void Serialize_AfterAChangeOfTheBonds_WritesTheNewStructure()
        {
            var formula = Formula.CreateNewChainCarbonFormula(3);
            Assert.AreEqual("linear:CCC", formula.Serialize());

            formula.AddAtom(new Atom(Element.Oxygen));
            Assert.AreEqual("linear:CCCO", formula.Serialize());
        }

        // The double bonds of an aromatic ring have no fixed place
        [TestCase("linear:C1=CC=C2C=CC=CC2=C1", "linear:C1=CC2=CC=CC=C2C=C1", TestName = "Naphthalene")]
        [TestCase("linear:CC1=CC=CC=N1", "linear:CC1=NC=CC=C1", TestName = "2-methylpyridine")]
        [TestCase("linear:C1=CC=C(C=C1)C2=CC=CC=C2", "linear:C1=CC=CC=C1C2=CC=CC=C2", TestName = "Biphenyl")]
        [TestCase("linear:CC1=C(C)C2=CC=CC=C2C=C1", "linear:CC1=CC=C2C=CC=CC2=C1C", TestName = "1,2-dimethylnaphthalene")]
        [TestCase("linear:C1=CC2=CC=CC=CC2=C1", "linear:C1C=C2C=CC=CC=C2C=1", TestName = "Azulene")]
        public void Serialize_OtherPlacesForTheDoubleBonds_GivesTheSameCode(string first, string second)
        {
            Assert.AreEqual(Code(first), Code(second));
        }

        [TestCase("linear:CC1(C)CCCCC1", "linear:CC1CCCCC1C", TestName = "1,1- and 1,2-dimethylcyclohexane")]
        [TestCase("linear:C1=CC=C2C=CC=CC2=C1", "linear:C1=CC2=CC=CC=CC2=C1", TestName = "Naphthalene and azulene")]
        [TestCase("linear:C1=CC=C2N=CC=CC2=C1", "linear:C1=CC=C2C=NC=CC2=C1", TestName = "Quinoline and isoquinoline")]
        [TestCase("linear:C1CCC2CCCCC2C1", "linear:C1CCCC1C2CCCC2", TestName = "Decalin and bicyclopentyl")]
        [TestCase("linear:CC1=CCCCC1", "linear:CC1C=CCCC1", TestName = "1- and 3-methylcyclohexene")]
        [TestCase("linear:C1CCCCN1", "linear:C1CCCCN1^1", TestName = "Piperidine and its ion")]
        public void Serialize_DifferentMolecules_GiveDifferentCodes(string first, string second)
        {
            Assert.AreNotEqual(Code(first), Code(second));
        }
    }
}
