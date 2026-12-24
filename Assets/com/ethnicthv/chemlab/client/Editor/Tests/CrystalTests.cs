using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.client.core.renderer;
using com.ethnicthv.chemlab.client.model;
using com.ethnicthv.chemlab.engine.api.element;
using com.ethnicthv.chemlab.engine.formula;
using com.ethnicthv.chemlab.engine.molecule;
using NUnit.Framework;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.tests
{
    public class CrystalTests
    {
        private const int MaxAtoms = 60;

        private static RenderProcessor Layout(string code, Vector3 offset = default)
        {
            return Layout(Formula.Deserialize(code), offset);
        }

        private static RenderProcessor Layout(Formula formula, Vector3 offset = default)
        {
            var processor = new RenderProcessor();
            processor.AddFormula(formula, offset);
            processor.Recalculate();
            return processor;
        }

        private static List<GenericAtomModel> GetAtoms(RenderProcessor processor)
        {
            return processor.Atoms.SelectMany(entry => entry.Value).ToList();
        }

        /// <summary>
        /// How many atoms of an element are the closest ones to the best surrounded atom of another element.
        /// </summary>
        private static int CountNeighbors(RenderProcessor processor, Element center, Element around)
        {
            return processor.Atoms[center].Max(atom =>
            {
                var distances = processor.Atoms[around].Where(other => other != atom)
                    .Select(other => Vector3.Distance(atom.Position, other.Position)).ToList();
                return distances.Count(distance => distance < distances.Min() + 0.01f);
            });
        }

        [TestCase("linear:Na^1.Cl^-1", Element.Sodium, 5, Element.Chlorine, 6)]
        [TestCase("linear:Ag^1.Br^-1", Element.Silver, 5, Element.Bromine, 6)]
        [TestCase("linear:Cs^1.Cl^-1", Element.Cesium, 8, Element.Chlorine, 1)]
        [TestCase("linear:Zn^2.S^-2", Element.Zinc, 4, Element.Sulfur, 2)]
        [TestCase("linear:Ca^2.F^-1.F^-1", Element.Calcium, 4, Element.Fluorine, 4)]
        [TestCase("linear:Na^1.Na^1.O^-2", Element.Sodium, 4, Element.Oxygen, 4)]
        [TestCase("linear:Al^3.F^-1.F^-1.F^-1", Element.Aluminum, 3, Element.Fluorine, 2)]
        public void Salt_HasTheNeighborsOfItsLattice(string code, Element first, int aroundFirst, Element second,
            int aroundSecond)
        {
            var processor = Layout(code);
            Assert.GreaterOrEqual(CountNeighbors(processor, first, second), aroundFirst);
            Assert.GreaterOrEqual(CountNeighbors(processor, second, first), aroundSecond);
        }

        [TestCase("linear:Cu", Element.Copper, 14)]
        [TestCase("linear:Ag", Element.Silver, 14)]
        [TestCase("linear:Fe", Element.Iron, 9)]
        [TestCase("linear:Na", Element.Sodium, 9)]
        [TestCase("linear:Mg", Element.Magnesium, 12)]
        [TestCase("linear:Zn", Element.Zinc, 12)]
        public void Metal_IsABlockOfAtoms(string code, Element element, int atLeast)
        {
            var processor = Layout(code);
            Assert.That(processor.Atoms[element].Count, Is.InRange(atLeast, MaxAtoms));
            Assert.IsEmpty(processor.BondLines);
            Assert.IsEmpty(processor.ChargeLabels);
        }

        [Test]
        public void Iron_HasEightNeighbors()
        {
            Assert.AreEqual(8, CountNeighbors(Layout("linear:Fe"), Element.Iron, Element.Iron));
        }

        [TestCase("linear:Hg", 1, TestName = "Mercury is a liquid")]
        [TestCase("linear:Cu^2", 1)]
        [TestCase("linear:HOH", 3)]
        [TestCase("linear:He", 1)]
        public void OtherSubstances_AreASingleMolecule(string code, int atoms)
        {
            Assert.AreEqual(atoms, GetAtoms(Layout(code)).Count);
        }

        private static IEnumerable<string> GetSalts()
        {
            //Note: the cases are listed before the molecules are registered
            Assert.IsNotNull(Molecules.SodiumChloride);
            return Molecule.GetAllMolecules().Where(molecule => molecule.IsSalt)
                .Select(molecule => molecule.GetFormula().Serialize()).Concat(new[]
                {
                    "linear:Cu^2.O^-1S(=O)(=O)O^-1.O.O.O.O.O",
                    "linear:Na^1.C1=CC=CC=C1C~(~O^-0.5)O^-0.5",
                    "linear:Ca^2.Ca^2.Ca^2.O^-1P(=O)(O^-1)O^-1.O^-1P(=O)(O^-1)O^-1",
                    "linear:Na^1.Na^1.O^-1S(=O)(=O)O^-1",
                    "linear:Al^3.Al^3.O^-2.O^-2.O^-2",
                    "linear:N^1.N^1.O^-1S(=O)(=O)O^-1",
                    "linear:K^1.Al^3.O^-1S(=O)(=O)O^-1.O^-1S(=O)(=O)O^-1"
                }).Distinct();
        }

        [TestCaseSource(nameof(GetSalts))]
        public void Salt_IsASmallBlockWithWholeIons(string code)
        {
            var formula = Formula.Deserialize(code);
            var processor = Layout(formula);
            var atoms = GetAtoms(processor);

            Assert.LessOrEqual(atoms.Count, Mathf.Max(MaxAtoms, formula.GetAtoms().Count));
            Assert.Greater(atoms.Count, formula.GetAtoms().Count);
            Assert.AreEqual(atoms.Count, processor.GetAtomCount());
            for (var i = 0; i < atoms.Count; i++)
            {
                for (var j = 0; j < i; j++)
                {
                    var distance = Vector3.Distance(atoms[i].Position, atoms[j].Position);
                    Assert.Greater(distance, 1f, atoms[i].GetAtom() + " and " + atoms[j].GetAtom());
                }
            }

            foreach (var atom in atoms)
            {
                var lines = processor.BondLines.Count(line => line.Item1 == atom.Position || line.Item2 == atom.Position);
                Assert.AreEqual(formula.GetAtomBonds(atom.GetAtom()).Count, lines, "bonds of " + atom.GetAtom());
            }

            foreach (var (start, end) in processor.BondLines) Assert.Less(Vector3.Distance(start, end), 4f);
        }

        [TestCaseSource(nameof(GetSalts))]
        public void Salt_ShowsTheChargeOfEachIonOnce(string code)
        {
            //Note: an ion with two charges that are far from each other shows both, as dichromate
            var labels = Formula.Deserialize(code).SplitParts().Where(part => part.GetAtoms().Sum(atom => atom.FormalCharge) != 0)
                .Select(part => part.Serialize()).Distinct().Sum(ion => Layout(ion).ChargeLabels.Count);
            Assert.AreEqual(labels, Layout(code).ChargeLabels.Count);
        }

        [Test]
        public void Block_IsAroundTheGivenPlace()
        {
            var offset = new Vector3(100, 20, -5);
            var (lowest, highest) = Layout("linear:Na^1.Cl^-1", offset).GetBound(0);
            Assert.Less(Vector3.Distance(offset, (lowest + highest) / 2), 0.01f);
        }

        [Test]
        public void SodiumChloride_ShowsTheLayersBehindTheFirst()
        {
            var seen = GetAtoms(Layout("linear:Na^1.Cl^-1")).Select(atom => (Vector2)atom.Position).ToList();
            for (var i = 0; i < seen.Count; i++)
            {
                for (var j = 0; j < i; j++) Assert.Greater(Vector2.Distance(seen[i], seen[j]), 0.2f);
            }
        }
    }
}
