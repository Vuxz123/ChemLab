using System.Globalization;
using System.Linq;
using com.ethnicthv.chemlab.client.ui.notebook;
using com.ethnicthv.chemlab.engine.molecule;
using NUnit.Framework;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.tests
{
    public class CompoundFormTests
    {
        private static int _count;

        //Note: compounds stay registered until the editor compiles again
        private static CompoundForm CreateForm()
        {
            return new CompoundForm { Id = $"form_{++_count}_{System.Guid.NewGuid():N}", Name = "Chloroethane", Formula = "linear:CCCl" };
        }

        private static void AssertRefused(CompoundForm form, string field, string error)
        {
            Assert.IsFalse(form.TryCreate(out var molecule, out var errors));
            Assert.IsNull(molecule);
            CollectionAssert.AreEqual(new[] { field }, errors.Keys);
            Assert.AreEqual(error, errors[field]);
        }

        [Test]
        public void OptionalFieldsLeftBlank_UseTheDefaults()
        {
            var form = CreateForm();
            Assert.IsTrue(form.TryCreate(out var molecule, out var errors));

            Assert.IsEmpty(errors);
            Assert.AreEqual(64.51f, molecule.GetMass(), 0.01f);
            Assert.AreSame(molecule, Molecule.GetMolecule(form.Id));
        }

        [TestCase(false, 350.15f)]
        [TestCase(true, 77f)]
        public void BoilingPoint_UsesTheChosenUnit(bool isKelvin, float expected)
        {
            var form = CreateForm();
            form.BoilingPoint = "77";
            form.IsBoilingPointInKelvins = isKelvin;

            form.TryCreate(out var molecule, out _);

            Assert.AreEqual(expected, molecule.GetBoilingPoint(), 0.01f);
        }

        [TestCase("-1")]
        [TestCase("0")]
        [TestCase("abc")]
        [TestCase("NaN")]
        public void WrongDensity_IsRefusedAndNothingIsRegistered(string density)
        {
            var form = CreateForm();
            form.Density = density;

            AssertRefused(form, nameof(CompoundForm.Density), UiText.NotAnAmount);
            Assert.IsFalse(Molecule.IsMolecule(form.Id));
        }

        [Test]
        public void Numbers_MeanTheSameInEveryCulture()
        {
            var culture = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = new CultureInfo("vi-VN");
                foreach (var density in new[] { "0.92", "0,92" })
                {
                    var form = CreateForm();
                    form.Density = density;
                    Assert.IsTrue(form.TryCreate(out var molecule, out _));
                    Assert.AreEqual(0.92f, molecule.GetDensity(), 1e-4f, density);
                }
            }
            finally
            {
                CultureInfo.CurrentCulture = culture;
            }
        }

        [Test]
        public void OptionalFields_ThatAreWrong_AreNotIgnored()
        {
            var form = CreateForm();
            form.BoilingPoint = "-300";
            form.DipoleMoment = "1.5";
            form.LiquidColor = "bluish";
            form.BurnIntensity = "2";

            Assert.IsFalse(form.TryCreate(out _, out var errors));

            Assert.AreEqual(UiText.NotATemperature, errors[nameof(CompoundForm.BoilingPoint)]);
            Assert.AreEqual(UiText.NotAWholeNumber(0), errors[nameof(CompoundForm.DipoleMoment)]);
            Assert.AreEqual(UiText.NotAColor, errors[nameof(CompoundForm.LiquidColor)]);
            Assert.AreEqual(UiText.IsMissing, errors[nameof(CompoundForm.BurningColor)], "a flame without a color");
        }

        [Test]
        public void TwoHeatCapacities_AreRefused()
        {
            var form = CreateForm();
            form.SpecificHeatCapacity = form.MolarHeatCapacity = "100";
            AssertRefused(form, nameof(CompoundForm.MolarHeatCapacity), UiText.OnlyOneHeat);
        }

        [Test]
        public void EmptyForm_TellsEveryFieldThatIsMissing()
        {
            Assert.IsFalse(new CompoundForm { Id = "  " }.TryCreate(out _, out var errors));

            CollectionAssert.AreEquivalent(new[] { "Id", "Name", "Formula" }, errors.Keys);
            Assert.IsTrue(errors.Values.All(error => error == UiText.IsMissing));
        }

        [Test]
        public void Id_OfAnotherCompound_IsRefused()
        {
            var form = CreateForm();
            form.Id = "water";

            AssertRefused(form, nameof(CompoundForm.Id), UiText.IdIsTaken);
            Assert.AreSame(Molecules.Water, Molecule.GetMolecule("water"));
        }

        [TestCase("linear:")]
        [TestCase("linear:C(")]
        [TestCase("no:such")]
        [TestCase("a:b:c")]
        [TestCase("Zz")]
        public void Structure_ThatCannotBeRead_IsRefused(string structure)
        {
            var form = CreateForm();
            form.Formula = structure;
            AssertRefused(form, nameof(CompoundForm.Formula), UiText.NotAStructure);
        }

        [Test]
        public void Structure_WithoutATopology_IsALine()
        {
            var form = CreateForm();
            form.Formula = "CCCl";
            Assert.IsTrue(form.TryCreate(out var molecule, out _));
            Assert.AreEqual(64.51f, molecule.GetMass(), 0.01f);
        }

        [Test]
        public void Ions_WhoseChargesDoNotAddUp_AreRefusedWithTheReason()
        {
            var form = CreateForm();
            form.Formula = "linear:Na^1.O^-2";
            Assert.IsTrue(CompoundForm.TryReadFormula(form.Formula, out _));

            Assert.IsFalse(form.TryCreate(out _, out var errors));

            StringAssert.DoesNotContain(form.Id, errors[nameof(CompoundForm.Formula)]);
            StringAssert.Contains("charges", errors[nameof(CompoundForm.Formula)]);
            Assert.IsFalse(Molecule.IsMolecule(form.Id));
        }

        [Test]
        public void Colors_AreUsed()
        {
            var form = CreateForm();
            form.LiquidColor = "#112233";
            Assert.IsTrue(form.TryCreate(out var molecule, out _));
            Assert.AreEqual(unchecked((int)0xFF112233), molecule.GetColor());
        }
    }
}
