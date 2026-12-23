using System.Linq;
using com.ethnicthv.chemlab.client.model;
using com.ethnicthv.chemlab.engine.formula;
using NUnit.Framework;

namespace com.ethnicthv.chemlab.client.tests
{
    public class IonRadiusTests
    {
        private static float Radius(string code)
        {
            return new GenericAtomModel(Formula.Deserialize("linear:" + code).GetAtoms().First()).Radius;
        }

        [Test]
        public void NegativeIons_AreLargerThanMostMetalIons()
        {
            foreach (var metal in new[] { "Na^1", "Ag^1", "K^1", "Cu^2", "Fe^3", "Ba^2" })
            {
                Assert.Greater(Radius("Cl^-1"), Radius(metal), metal);
            }
        }

        [Test]
        public void MetalIon_IsSmallerThanItsAtom()
        {
            foreach (var metal in new[] { "Na", "Ag", "K", "Mg", "Zn" })
            {
                Assert.Less(Radius(metal + (metal is "Mg" or "Zn" ? "^2" : "^1")), Radius(metal), metal);
            }

            Assert.Less(Radius("Fe^3"), Radius("Fe^2"));
        }

        [Test]
        public void ChargedAtomInAMolecule_KeepsItsSize()
        {
            var atoms = Formula.Deserialize("linear:O^-1N^1(=O)O^-1").GetAtoms();
            foreach (var atom in atoms)
            {
                Assert.AreEqual(ElementAtomRadius.Radius[atom.GetElement()], new GenericAtomModel(atom).Radius);
            }
        }
    }
}
