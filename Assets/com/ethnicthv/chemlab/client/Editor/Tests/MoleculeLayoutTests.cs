using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.client.core.renderer;
using com.ethnicthv.chemlab.client.model;
using com.ethnicthv.chemlab.engine.api.atom;
using com.ethnicthv.chemlab.engine.api.element;
using com.ethnicthv.chemlab.engine.formula;
using NUnit.Framework;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.tests
{
    public class MoleculeLayoutTests
    {
        private const string Naphthalene = "linear:C1=CC=C2C=CC=CC2=C1";
        private const string Biphenyl = "linear:C1=CC=C(C=C1)C2=CC=CC=C2";
        private const string Camphor = "linear:CC1(C)C2CCC1(C)C(=O)C2";
        private const string Cubane = "linear:C12C3C4C1C5C2C3C45";

        private static RenderProcessor Layout(string code, Vector3 offset = default)
        {
            var processor = new RenderProcessor();
            processor.AddFormula(Formula.Deserialize(code), offset);
            processor.Recalculate();
            return processor;
        }

        [TestCase("linear:CCOH")]
        [TestCase("linear:CC(CC)CC")]
        [TestCase("benzene:")]
        [TestCase("benzene:C,C")]
        [TestCase("linear:C1CC1")]
        [TestCase("linear:C1CCCCC1C")]
        [TestCase("linear:CC1CCCCC1(C)C")]
        [TestCase(Naphthalene)]
        [TestCase(Biphenyl)]
        [TestCase(Camphor)]
        [TestCase(Cubane)]
        [TestCase("linear:C1=CC=C2C(=C1)C=CC3=CC=CC=C32", TestName = "Phenanthrene")]
        [TestCase("linear:C1=CC2=C3C(=C1)C=CC3=CC=C2", TestName = "Acenaphthylene")]
        [TestCase("linear:C1=CC=C2C(=C1)C=CN2", TestName = "Indole")]
        [TestCase("linear:CN1C=NC2=C1C(=O)N(C)C(=O)N2C", TestName = "Caffeine")]
        [TestCase("linear:C1CCC2CCCCC2C1", TestName = "Decalin")]
        [TestCase("linear:C1CCC2(CC1)CCCC2", TestName = "Spiro rings")]
        [TestCase("linear:C1CC2CCC1C2", TestName = "Norbornane")]
        [TestCase("linear:C1CCCCC1C2CCCCC2", TestName = "Bicyclohexyl")]
        [TestCase("linear:C1=CC=C(C=C1)CC2=CC=CC=C2", TestName = "Diphenylmethane")]
        [TestCase("linear:C1=CC=C(C=C1)C=CC2=CC=CC=C2", TestName = "Stilbene")]
        [TestCase("benzene:OC(=O)C,C(=O)OH", TestName = "Aspirin")]
        [TestCase("benzene:CC")]
        [TestCase("benzene:C(=O)OH")]
        [TestCase("benzene:OH,,,N")]
        public void Atoms_DoNotOverlap(string code)
        {
            var atoms = Layout(code).Atoms.SelectMany(entry => entry.Value).ToList();

            for (var i = 0; i < atoms.Count; i++)
            {
                for (var j = 0; j < i; j++)
                {
                    Assert.Greater(Vector3.Distance(atoms[i].Position, atoms[j].Position), 1f,
                        atoms[i].GetAtom() + " " + i + " and " + atoms[j].GetAtom() + " " + j);
                }
            }
        }

        [TestCase("linear:C1CC1")]
        [TestCase("linear:N1=CC=CC=C1")]
        [TestCase("linear:O1C=CC=C1")]
        [TestCase(Naphthalene)]
        [TestCase(Biphenyl)]
        [TestCase(Camphor)]
        [TestCase(Cubane)]
        [TestCase("linear:C1=CC2=C3C(=C1)C=CC3=CC=C2", TestName = "Acenaphthylene bonds")]
        [TestCase("linear:C1CCC2(CC1)CCCC2", TestName = "Spiro bonds")]
        [TestCase("linear:C1CC2CCC1C2", TestName = "Norbornane bonds")]
        public void Bonds_OfRings_AreNotStretched(string code)
        {
            var formula = Formula.Deserialize(code);
            var positions = Positions(formula);

            foreach (var bond in formula.GetBonds())
            {
                var (first, second) = (bond.GetSourceAtom(), bond.GetDestinationAtom());
                var expected = ElementAtomRadius.Radius[first.GetElement()] +
                               ElementAtomRadius.Radius[second.GetElement()] + 1;
                Assert.AreEqual(expected, Vector3.Distance(positions[first], positions[second]), expected * 0.15f,
                    first + " to " + second);
            }
        }

        [TestCase("linear:CC(=O)OH")]
        [TestCase("linear:C=C")]
        [TestCase("linear:OC=O")]
        [TestCase("benzene:C(=O)OH")]
        public void AtomsWithThreeBonds_HaveAnglesOf120Degrees(string code)
        {
            var formula = Formula.Deserialize(code);
            var positions = Positions(formula);
            foreach (var atom in formula.GetAtoms())
            {
                var directions = formula.GetAtomBonds(atom)
                    .Select(bond => positions[bond.GetDestinationAtom()] - positions[atom]).ToList();
                if (directions.Count != 3) continue;

                Assert.AreEqual(120, Vector3.Angle(directions[0], directions[1]), 0.5f);
                Assert.AreEqual(120, Vector3.Angle(directions[1], directions[2]), 0.5f);
                Assert.AreEqual(120, Vector3.Angle(directions[2], directions[0]), 0.5f);
            }
        }

        [Test]
        public void Naphthalene_IsFlat()
        {
            foreach (var position in Positions(Formula.Deserialize(Naphthalene)).Values)
            {
                Assert.AreEqual(0, position.z, 0.001f);
            }
        }

        [Test]
        public void Cubane_IsACube()
        {
            var formula = Formula.Deserialize(Cubane);
            var positions = Positions(formula);
            foreach (var ring in formula.GetRings())
            {
                var corners = ring.Atoms.Select(atom => positions[atom]).ToList();
                Assert.AreEqual(90, Vector3.Angle(corners[1] - corners[0], corners[3] - corners[0]), 3);
                Assert.AreEqual(90, Vector3.Angle(corners[1] - corners[2], corners[3] - corners[2]), 3);
            }
        }

        private static Dictionary<Atom, Vector3> Positions(Formula formula)
        {
            var processor = new RenderProcessor();
            processor.AddFormula(formula, Vector3.zero);
            processor.Recalculate();
            return processor.Atoms.SelectMany(entry => entry.Value).ToDictionary(atom => atom.GetAtom(), atom => atom.Position);
        }

        [Test]
        public void Benzene_IsAFlatRegularHexagon()
        {
            var processor = Layout("benzene:", new Vector3(3, 4, 5));

            var carbons = processor.Atoms[Element.Carbon].Select(atom => atom.Position).ToList();
            var center = carbons.Aggregate(Vector3.zero, (sum, position) => sum + position) / 6;
            var bondLengths = processor.DoubleBonds.Select(bond => bond.GetModelMatrix().lossyScale.y).ToList();

            Assert.AreEqual(3, bondLengths.Count);
            Assert.AreEqual(3 + 6, processor.SingleBonds.Count);
            foreach (var carbon in carbons)
            {
                Assert.AreEqual(carbons[0].z, carbon.z, 0.001f);
                Assert.AreEqual(bondLengths[0], Vector3.Distance(center, carbon), 0.001f);
            }

            Assert.AreEqual(bondLengths.Max(), bondLengths.Min(), 0.001f);
        }
    }
}
