using com.ethnicthv.chemlab.client.ui.menu.newcompound;
using com.ethnicthv.chemlab.engine.formula;
using com.ethnicthv.chemlab.engine.molecule;
using NUnit.Framework;

namespace com.ethnicthv.chemlab.client.tests
{
    public class CompoundFormTests
    {
        private static CompoundForm CreateForm(string id)
        {
            return new CompoundForm { Id = id, Name = "Chloroethane", Formula = Formula.Deserialize("linear:CCCl") };
        }

        [Test]
        public void TryCreateBuilder_OptionalFieldsLeftBlank_UsesTheDefaults()
        {
            Assert.IsTrue(CreateForm("form_blank").TryCreateBuilder(out var builder, out var error));

            Assert.IsNull(error);
            Assert.AreEqual(64.51f, builder.Build().GetMass(), 0.01f);
        }

        [TestCase(false, 350.15f)]
        [TestCase(true, 77f)]
        public void TryCreateBuilder_BoilingPoint_UsesTheChosenUnit(bool isKelvin, float expected)
        {
            var form = CreateForm("form_unit_" + isKelvin);
            form.BoilingPoint = "77";
            form.IsBoilingPointInKelvins = isKelvin;

            form.TryCreateBuilder(out var builder, out _);

            Assert.AreEqual(expected, builder.Build().GetBoilingPoint(), 0.01f);
        }

        [TestCase("-1")]
        [TestCase("0")]
        [TestCase("abc")]
        public void TryCreateBuilder_InvalidDensity_IsRefusedAndNothingIsRegistered(string density)
        {
            var form = CreateForm("form_refused");
            form.Density = density;

            Assert.IsFalse(form.TryCreateBuilder(out _, out var error));

            Assert.AreEqual("Invalid density", error);
            Assert.IsFalse(Molecule.IsMolecule("form_refused"));
        }

        [Test]
        public void TryCreateBuilder_MissingIdOrFormula_IsRefused()
        {
            var noFormula = CreateForm("form_no_formula");
            noFormula.Formula = null;

            Assert.IsFalse(CreateForm("").TryCreateBuilder(out _, out var idError));
            Assert.IsFalse(noFormula.TryCreateBuilder(out _, out var formulaError));

            Assert.AreEqual("Invalid id or name", idError);
            Assert.AreEqual("Invalid formula", formulaError);
        }
    }
}
