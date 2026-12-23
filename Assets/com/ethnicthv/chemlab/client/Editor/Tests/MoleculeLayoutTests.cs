using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.client.core.renderer;
using com.ethnicthv.chemlab.client.model;
using com.ethnicthv.chemlab.engine.api;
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
        [TestCase("benzene:N^1(=O)O^-1")]
        [TestCase("benzene:S(=O)(=O)OH")]
        [TestCase("benzene:C,N^1(=O)O^-1,,N^1(=O)O^-1")]
        [TestCase("benzene:OH,OH,OH")]
        [TestCase("linear:HOCC(OH)COH")]
        [TestCase("linear:CN(C)CCN(C)C")]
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

        // Free electron pairs take room too, except when they are shared with a double bond or an aromatic ring
        [TestCase("linear:HOH", Element.Oxygen, 104.5f, TestName = "Water")]
        [TestCase("linear:CCOH", Element.Oxygen, 104.5f, TestName = "Ethanol")]
        [TestCase("linear:COC", Element.Oxygen, 104.5f, TestName = "Ether")]
        [TestCase("benzene:OH", Element.Oxygen, 104.5f, TestName = "Phenol")]
        [TestCase("benzene:COH", Element.Oxygen, 104.5f, TestName = "Benzyl alcohol")]
        [TestCase("linear:N", Element.Nitrogen, 109.5f, TestName = "Ammonia")]
        [TestCase("linear:CN", Element.Nitrogen, 109.5f, TestName = "Methylamine")]
        [TestCase("linear:CN(C)C", Element.Nitrogen, 109.5f, TestName = "Trimethylamine")]
        [TestCase("benzene:N", Element.Nitrogen, 120f, TestName = "Aniline")]
        [TestCase("linear:CC(=O)N", Element.Nitrogen, 120f, TestName = "Acetamide")]
        [TestCase("linear:CC=NC", Element.Nitrogen, 120f, TestName = "Imine")]
        [TestCase("benzene:N^1(=O)O^-1", Element.Nitrogen, 120f, TestName = "Nitrobenzene")]
        [TestCase("linear:O=C=O", Element.Carbon, 180f, TestName = "Carbon dioxide")]
        [TestCase("linear:C#N", Element.Carbon, 180f, TestName = "Hydrogen cyanide")]
        public void Atoms_HaveTheRightAngles(string code, Element element, float expected)
        {
            var formula = Formula.Deserialize(code);
            var positions = Positions(formula);
            var checkedAngles = 0;
            foreach (var atom in formula.GetAtoms().Where(atom => atom.GetElement() == element))
            {
                var directions = formula.GetAtomBonds(atom)
                    .Select(bond => positions[bond.GetDestinationAtom()] - positions[atom]).ToList();
                for (var i = 0; i < directions.Count; i++)
                {
                    for (var j = 0; j < i; j++)
                    {
                        Assert.AreEqual(expected, Vector3.Angle(directions[i], directions[j]), 0.5f);
                        checkedAngles++;
                    }
                }
            }

            Assert.Greater(checkedAngles, 0);
        }

        [TestCase("benzene:OH")]
        [TestCase("benzene:C(=O)OH")]
        [TestCase("benzene:N")]
        public void GroupsOfAFlatRing_StayInItsPlane(string code)
        {
            foreach (var position in Positions(Formula.Deserialize(code)).Values) Assert.AreEqual(0, position.z, 0.001f);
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

        [TestCase("linear:CC=zCC", true)]
        [TestCase("linear:CC=eCC", false)]
        [TestCase("linear:CCC=zCCC", true)]
        [TestCase("linear:CCC=eCCC", false)]
        [TestCase("linear:ClC=zCCl", true)]
        [TestCase("linear:ClC=eCCl", false)]
        [TestCase("linear:CC(C)C=zCC(C)C", true)]
        [TestCase("linear:C1=CC=C(C=C1)C=eCC2=CC=CC=C2", false)]
        [TestCase("linear:C1=CC=C(C=C1)C=zCC2=CC=CC=C2", true)]
        public void Ends_AreOnTheirSideOfTheDoubleBond(string code, bool isSameSide)
        {
            var formula = Formula.Deserialize(code);
            var positions = Positions(formula);
            var (first, second) = formula.GetAtoms().SelectMany(formula.GetAtomBonds)
                .Where(bond => bond.GetBondType() == Bond.BondType.Double &&
                               !formula.GetRings().Any(ring => ring.Atoms.Contains(bond.GetSourceAtom())))
                .Select(bond => (bond.GetSourceAtom(), bond.GetDestinationAtom())).First();
            var axis = positions[second] - positions[first];

            Vector3 GetSide(Atom atom, Atom other) => Vector3.ProjectOnPlane(positions[formula.GetAtomBonds(atom)
                .Select(bond => bond.GetDestinationAtom())
                .First(end => end != other && end.GetElement() != Element.Hydrogen)] - positions[atom], axis);

            Assert.AreEqual(isSameSide ? 0 : 180, Vector3.Angle(GetSide(first, second), GetSide(second, first)), 1f);
        }

        [TestCase("benzene:", 6)]
        [TestCase(Naphthalene, 11)]
        [TestCase("linear:N1C=CC=C1", 5)]
        public void AromaticBonds_AreAllTheSame(string code, int count)
        {
            var processor = Layout(code);
            Assert.AreEqual(count, processor.SharedBonds.Count);
            Assert.IsEmpty(processor.DoubleBonds);
        }

        [Test]
        public void DashedLine_IsInsideTheRing()
        {
            var processor = Layout("benzene:");
            var carbons = processor.Atoms[Element.Carbon].Select(atom => atom.Position).ToList();
            var center = carbons.Aggregate(Vector3.zero, (sum, position) => sum + position) / 6;
            var middles = GetSharedParts(processor)
                .ToLookup(part => part.lossyScale.y > 1, part => part.MultiplyPoint(Vector3.up / 2));

            Assert.AreEqual(6, middles[true].Count());
            Assert.AreEqual(middles[true].Min(DistanceToCenter), middles[true].Max(DistanceToCenter), 0.001f);
            Assert.Less(middles[false].Min(DistanceToCenter), middles[true].Min(DistanceToCenter) - 0.1f);
            foreach (var middle in middles.SelectMany(part => part)) Assert.AreEqual(center.z, middle.z, 0.001f);

            float DistanceToCenter(Vector3 point) => Vector3.Distance(point, center);
        }

        private static IEnumerable<Matrix4x4> GetSharedParts(RenderProcessor processor)
        {
            var matrices = new MoleculeMatrices();
            matrices.BuildBonds(processor, 0.1f);
            return matrices.SharedBonds;
        }

        [Test]
        public void Benzene_IsAFlatRegularHexagon()
        {
            var processor = Layout("benzene:", new Vector3(3, 4, 5));

            var carbons = processor.Atoms[Element.Carbon].Select(atom => atom.Position).ToList();
            var center = carbons.Aggregate(Vector3.zero, (sum, position) => sum + position) / 6;
            var bondLengths = GetSharedParts(processor).Where(part => part.lossyScale.y > 1)
                .Select(part => part.lossyScale.y).ToList();

            Assert.AreEqual(6, bondLengths.Count);
            Assert.AreEqual(6, processor.SingleBonds.Count);
            foreach (var carbon in carbons)
            {
                Assert.AreEqual(carbons[0].z, carbon.z, 0.001f);
                Assert.AreEqual(bondLengths[0], Vector3.Distance(center, carbon), 0.001f);
            }

            Assert.AreEqual(bondLengths.Max(), bondLengths.Min(), 0.001f);
        }
    }
}
