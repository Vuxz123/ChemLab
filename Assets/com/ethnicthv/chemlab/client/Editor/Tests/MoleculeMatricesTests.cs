using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.client.core.renderer;
using com.ethnicthv.chemlab.client.model;
using com.ethnicthv.chemlab.client.model.bond;
using com.ethnicthv.chemlab.engine.formula;
using NUnit.Framework;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.tests
{
    public class MoleculeMatricesTests
    {
        private RenderProcessor _processor;
        private MoleculeMatrices _matrices;

        [SetUp]
        public void CreateMolecule()
        {
            _processor = new RenderProcessor();
            _processor.AddFormula(Formula.Deserialize("linear:C#CC=CCOH"), Vector3.one);
            _processor.Recalculate();
            _matrices = new MoleculeMatrices();
        }

        private static void AssertSame(IEnumerable<Matrix4x4> expected, Matrix4x4[] actual)
        {
            var expectedMatrices = expected.ToArray();
            Assert.IsNotEmpty(expectedMatrices);
            Assert.AreEqual(expectedMatrices.Length, actual.Length);
            for (var i = 0; i < actual.Length; i++)
            {
                for (var j = 0; j < 16; j++)
                {
                    Assert.AreEqual(expectedMatrices[i][j], actual[i][j], 0.0001f);
                }
            }
        }

        [Test]
        public void Build_GivesTheModelMatrices()
        {
            var atoms = _processor.Atoms.SelectMany(entry => entry.Value).ToList();

            _matrices.BuildAtoms(atoms);
            _matrices.BuildBonds(_processor, BondModel.BondRadius);

            AssertSame(atoms.Select(atom => atom.GetModelMatrix()), _matrices.Atoms);
            AssertSame(_processor.SingleBonds.Select(bond => bond.GetModelMatrix()), _matrices.SingleBonds);
            AssertSame(_processor.DoubleBonds.Select(bond => bond.GetModelMatrix()), _matrices.DoubleBonds);
            AssertSame(_processor.TripleBonds.Select(bond => bond.GetModelMatrix()), _matrices.TripleBonds);
        }

        [Test]
        public void BuildBonds_OnlyBuildsAgainWhenSomethingChanged()
        {
            _matrices.BuildBonds(_processor, 0.1f);
            var first = _matrices.SingleBonds;

            _matrices.BuildBonds(_processor, 0.1f);
            Assert.AreSame(first, _matrices.SingleBonds);

            _matrices.BuildBonds(_processor, 0.2f);
            Assert.AreNotSame(first, _matrices.SingleBonds);

            var second = _matrices.SingleBonds;
            _matrices.InvalidateBonds();
            _matrices.BuildBonds(_processor, 0.2f);
            Assert.AreNotSame(second, _matrices.SingleBonds);
        }
    }
}
