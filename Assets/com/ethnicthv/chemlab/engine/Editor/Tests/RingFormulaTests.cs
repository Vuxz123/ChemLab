using System;
using System.Linq;
using com.ethnicthv.chemlab.engine.api.element;
using com.ethnicthv.chemlab.engine.formula;
using com.ethnicthv.chemlab.engine.molecule;
using NUnit.Framework;

namespace com.ethnicthv.chemlab.engine.tests
{
    public class RingFormulaTests
    {
        private static string Count(Formula formula)
        {
            return string.Join(" ", formula.GetAtoms().GroupBy(atom => atom.GetElement().ToString())
                .OrderBy(group => group.Key, StringComparer.Ordinal).Select(group => group.Key + group.Count()));
        }

        /// <summary>
        /// The code written from the structure, as a clone forgets the code it was read from.
        /// </summary>
        private static string Rewrite(string code)
        {
            return ((Formula)Formula.Deserialize(code).Clone()).Serialize();
        }

        [TestCase("benzene:", "Carbon6 Hydrogen6")]
        [TestCase("benzene:,,,,,", "Carbon6 Hydrogen6")]
        [TestCase("benzene:C", "Carbon7 Hydrogen8")]
        [TestCase("benzene:C,,,C", "Carbon8 Hydrogen10")]
        [TestCase("benzene:OH", "Carbon6 Hydrogen6 Oxygen1")]
        [TestCase("benzene:N", "Carbon6 Hydrogen7 Nitrogen1")]
        [TestCase("benzene:C(=O)OH", "Carbon7 Hydrogen6 Oxygen2")]
        [TestCase("benzene:Cl,Cl,Cl,Cl,Cl,Cl", "Carbon6 Chlorine6")]
        public void Deserialize_Benzene_HasTheRightAtoms(string code, string expected)
        {
            Assert.AreEqual(expected, Count(Formula.Deserialize(code)));
        }

        [Test]
        public void Deserialize_Benzene_IsAnAromaticRingOfSixCarbons()
        {
            var formula = Formula.Deserialize("benzene:C");

            Assert.IsTrue(formula.IsCyclic);
            Assert.IsTrue(formula.IsAromatic);
            Assert.AreEqual(1, formula.GetRings().Count);
            Assert.AreEqual(6, formula.GetRings()[0].Atoms.Distinct().Count());
            foreach (var carbon in formula.GetRings()[0].Atoms)
            {
                Assert.AreEqual(Element.Carbon, carbon.GetElement());
                Assert.AreEqual(3, formula.GetAtomBonds(carbon).Count);
                Assert.AreEqual(4d, FormulaHelper.GetTotalConnections(carbon, formula.GetAtomBonds(carbon)));
            }
        }

        [Test]
        public void Deserialize_MoreGroupsThanThereIsRoomFor_Throws()
        {
            var exception = Assert.Throws<Exception>(() => Formula.Deserialize("benzene:C,C,C,C,C,C,C"));

            StringAssert.Contains("too many groups", exception.InnerException?.Message);
        }

        [TestCase("benzene:")]
        [TestCase("benzene:C")]
        [TestCase("benzene:C,C")]
        [TestCase("benzene:C,,C")]
        [TestCase("benzene:C,,,C")]
        [TestCase("benzene:C(=O)OH")]
        [TestCase("benzene:C=C")]
        [TestCase("benzene:N,,,CC(C)C")]
        public void Serialize_ThenDeserialize_GivesTheSameMolecule(string code)
        {
            var rewritten = Rewrite(code);

            Assert.AreEqual(Count(Formula.Deserialize(code)), Count(Formula.Deserialize(rewritten)), rewritten);
            Assert.AreEqual(rewritten, Rewrite(rewritten));
        }

        // Turned or flipped, it is still the same molecule
        [TestCase("benzene:C", "benzene:,,C")]
        [TestCase("benzene:C,C", "benzene:C,,,,,C")]
        [TestCase("benzene:C,OH", "benzene:O,C")]
        [TestCase("benzene:C,,N,Cl", "benzene:,Cl,N,,C")]
        public void Serialize_SameMoleculeWrittenInAnotherWay_GivesTheSameCode(string first, string second)
        {
            Assert.AreEqual(Formula.Deserialize(first).Serialize(), Formula.Deserialize(second).Serialize());
        }

        [Test]
        public void Serialize_OrthoMetaAndPara_AreDifferent()
        {
            var codes = new[] { "benzene:C,C", "benzene:C,,C", "benzene:C,,,C" }.Select(Rewrite);

            CollectionAssert.AllItemsAreUnique(codes);
        }

        [TestCase("benzene:", "Aromatic")]
        [TestCase("benzene:OH", "Aromatic Phenol")]
        [TestCase("benzene:COH", "Alcohol Aromatic")]
        [TestCase("benzene:C=C", "Alkene Aromatic")]
        [TestCase("benzene:C(=O)OH", "Aromatic CarboxylicAcid")]
        [TestCase("benzene:N", "Amine Aromatic")]
        [TestCase("benzene:Cl", "Aromatic Halide")]
        public void Groups_OfAromaticMolecules(string code, string expected)
        {
            var molecule = Molecule.Builder.Create(true).Structure(Formula.Deserialize(code)).Build();

            Assert.AreEqual(expected, string.Join(" ", molecule.GetGroups()
                .SelectMany(group => molecule.GetAtomsInGroup(group).Select(_ => group.ToString()))
                .OrderBy(name => name, StringComparer.Ordinal)));
        }

        [Test]
        public void EstimatedBoilingPoint_Phenol_IncludesHydrogenBonding()
        {
            // The registered phenol has its real boiling point
            var phenol = Molecule.Builder.Create(true).Structure(Formula.Deserialize("benzene:OH,C")).Build();

            Assert.AreEqual(2.042599f * phenol.GetMass() + 178.17686f + 34.32621f, phenol.GetBoilingPoint(), 0.01f);
        }
    }
}
