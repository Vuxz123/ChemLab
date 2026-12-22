using System.Linq;
using com.ethnicthv.chemlab.client.core.renderer;
using com.ethnicthv.chemlab.engine.api.element;
using com.ethnicthv.chemlab.engine.formula;
using NUnit.Framework;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.tests
{
    public class MoleculeLayoutTests
    {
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
