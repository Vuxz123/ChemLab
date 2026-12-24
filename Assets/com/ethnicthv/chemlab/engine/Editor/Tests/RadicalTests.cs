using com.ethnicthv.chemlab.engine.api.element;
using com.ethnicthv.chemlab.engine.formula;
using com.ethnicthv.chemlab.engine.molecule;
using NUnit.Framework;

namespace com.ethnicthv.chemlab.engine.tests
{
    public class RadicalTests
    {
        [TestCase("linear:N*=O", 0)]
        [TestCase("linear:O=N*=O", 0)]
        [TestCase("linear:N=O", 1)]
        [TestCase("linear:C*C", 5)]
        [TestCase("linear:HO*", 1)]
        [TestCase("linear:S**", 0)]
        [TestCase("linear:S", 2)]
        [TestCase("linear:C****", 0)]
        [TestCase("linear:C**=O", 0)]
        public void SingleElectron_TakesThePlaceOfAHydrogen(string code, int hydrogens)
        {
            var formula = Formula.Deserialize(code);
            var count = 0;
            foreach (var atom in formula.GetAtoms())
                if (atom.GetElement() == Element.Hydrogen) count++;
            Assert.AreEqual(hydrogens, count);
        }

        [TestCase("linear:N*=O", "linear:O=N*")]
        [TestCase("linear:O=N*=O", "linear:N*=(=O)O")]
        [TestCase("linear:C1C*C1", "linear:C1*CC1")]
        public void Code_DoesNotDependOnTheOrder(string first, string second)
        {
            var code = Formula.Deserialize(first).Serialize();
            StringAssert.Contains("*", code);
            Assert.AreEqual(code, Formula.Deserialize(code).Serialize());
            Assert.AreEqual(code, Formula.Deserialize(second).Serialize());
        }

        [Test]
        public void Oxides_AreNotTheirHydrides()
        {
            Assert.AreEqual(30.006f, Molecules.NitricOxide.GetMass(), 0.01f);
            Assert.AreEqual(46.005f, Molecules.NitrogenDioxide.GetMass(), 0.01f);
            Assert.AreNotEqual(Formula.Deserialize("linear:N=O").Serialize(), Formula.Deserialize("linear:N*=O").Serialize());
        }
    }
}
