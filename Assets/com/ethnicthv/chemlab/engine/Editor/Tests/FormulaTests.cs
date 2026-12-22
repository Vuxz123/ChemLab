using com.ethnicthv.chemlab.engine.api.atom;
using com.ethnicthv.chemlab.engine.api.element;
using com.ethnicthv.chemlab.engine.formula;
using com.ethnicthv.chemlab.engine.molecule;
using NUnit.Framework;

namespace com.ethnicthv.chemlab.engine.tests
{
    public class FormulaTests
    {
        [Test]
        public void IsAromatic_LinearMolecule_IsFalse()
        {
            Assert.IsFalse(Molecules.Water.IsAromatic());
        }

        [Test]
        public void Clone_LinearFormula_CanBeExtendedWithoutChangingTheOriginal()
        {
            var original = Formula.CreateNewCarbonFormula();

            var clone = (Formula)original.Clone();
            clone.AddAtom(new Atom(Element.Hydrogen));

            Assert.AreEqual(2, clone.GetAtoms().Count);
            Assert.AreEqual(1, original.GetAtoms().Count);
        }
    }
}
