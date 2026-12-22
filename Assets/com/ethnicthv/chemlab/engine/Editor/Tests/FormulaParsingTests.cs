using System;
using System.Globalization;
using System.Linq;
using com.ethnicthv.chemlab.engine.api;
using com.ethnicthv.chemlab.engine.api.element;
using com.ethnicthv.chemlab.engine.formula;
using NUnit.Framework;

namespace com.ethnicthv.chemlab.engine.tests
{
    public class FormulaParsingTests
    {
        private static int Count(Formula formula, Element element)
        {
            return formula.GetAtoms().Count(atom => atom.GetElement() == element);
        }

        [TestCase("linear:CCOH", 2, 6, 1)]
        [TestCase("linear:CC(C)C", 4, 10, 0)]
        [TestCase("linear:C=C", 2, 4, 0)]
        [TestCase("linear:C#C", 2, 2, 0)]
        [TestCase("linear:CCC(=O)OH", 3, 6, 2)]
        [TestCase("linear:CC(=O)OC", 3, 6, 2)]
        [TestCase("linear:C", 1, 4, 0)]
        [TestCase("linear:CC^1", 2, 5, 0)]
        [TestCase("linear:CC~(~O^-0.5)O^-0.5", 2, 3, 2)]
        public void Deserialize_LinearFormula_AddsTheMissingHydrogens(string code, int carbon, int hydrogen, int oxygen)
        {
            var formula = Formula.Deserialize(code);

            Assert.AreEqual((carbon, hydrogen, oxygen), (Count(formula, Element.Carbon),
                Count(formula, Element.Hydrogen), Count(formula, Element.Oxygen)));
        }

        [TestCase("linear:CC", Bond.BondType.Single)]
        [TestCase("linear:C=C", Bond.BondType.Double)]
        [TestCase("linear:C#C", Bond.BondType.Triple)]
        public void Deserialize_BondSymbol_GivesTheBondBetweenTheCarbons(string code, Bond.BondType expected)
        {
            var bond = Formula.Deserialize(code).GetBonds().First(b =>
                b.GetSourceAtom().GetElement() == Element.Carbon &&
                b.GetDestinationAtom().GetElement() == Element.Carbon);

            Assert.AreEqual(expected, bond.GetBondType());
        }

        [Test]
        public void Deserialize_ChargeSymbol_IsKeptOnTheAtom()
        {
            var formula = Formula.Deserialize("linear:O=S(=O)(OH)O^-1");

            Assert.AreEqual(-1f, formula.GetAtoms().Sum(atom => atom.FormalCharge));
        }

        [TestCase("CCOH")]
        [TestCase("not_a_topology:C")]
        public void Deserialize_InvalidCode_Throws(string code)
        {
            Assert.Throws<Exception>(() => Formula.Deserialize(code));
        }

        [TestCase("linear:CCOH")]
        [TestCase("linear:CC(C)C")]
        [TestCase("linear:CCC(=O)OH")]
        [TestCase("linear:C#C")]
        [TestCase("linear:CC~(~O^-0.5)O^-0.5")]
        public void Serialize_ThenDeserialize_GivesTheSameAtoms(string code)
        {
            var original = Formula.Deserialize(code);
            //Note: a clone forgets the code it was read from
            var copy = Formula.Deserialize(((Formula)original.Clone()).Serialize());

            foreach (var element in new[] { Element.Carbon, Element.Hydrogen, Element.Oxygen })
            {
                Assert.AreEqual(Count(original, element), Count(copy, element), element.ToString());
            }
        }

        [Test]
        public void Serialize_BranchesOfTheSameMass_AreAlwaysInTheSameOrder()
        {
            string Rewrite(string code) => ((Formula)Formula.Deserialize(code).Clone()).Serialize();

            Assert.AreEqual(Rewrite("linear:CC(=O)OH"), Rewrite("linear:CC=(OH)O"));
        }

        [Test]
        public void Deserialize_FractionalCharge_DoesNotDependOnTheSystemLanguage()
        {
            var culture = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = new CultureInfo("vi-VN");

                var acetate = Formula.Deserialize("linear:CC~(~O^-0.5)O^-0.5");
                var copy = Formula.Deserialize(((Formula)acetate.Clone()).Serialize());

                Assert.AreEqual(-1f, acetate.GetAtoms().Sum(atom => atom.FormalCharge));
                Assert.AreEqual(-1f, copy.GetAtoms().Sum(atom => atom.FormalCharge));
            }
            finally
            {
                CultureInfo.CurrentCulture = culture;
            }
        }
    }
}
