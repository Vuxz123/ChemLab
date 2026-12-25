using System;
using System.Collections.Generic;
using com.ethnicthv.chemlab.engine.api.molecule;
using com.ethnicthv.chemlab.engine.formula;
using com.ethnicthv.chemlab.engine.molecule;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.ui.notebook
{
    /// <summary>
    /// The texts typed in the new compound form. Checks them and makes the molecule they describe.
    /// </summary>
    public class CompoundForm
    {
        private const float ZeroCelsius = 273.15f;

        public string Id;
        public string Name;
        public string Formula;
        public string Density;
        public string BoilingPoint;
        public bool IsBoilingPointInKelvins;
        public string DipoleMoment;
        public string SpecificHeatCapacity;
        public string MolarHeatCapacity;
        public string LatentHeat;
        public string LiquidColor;
        public string BurningColor;
        public string BurnIntensity;
        public string GasColor;
        public string SolidColor;
        public MoleculeTag[] Tags = Array.Empty<MoleculeTag>();

        /// <summary>
        /// Read a structure. Without a topology it is a line, as most are.
        /// </summary>
        public static bool TryReadFormula(string text, out Formula formula)
        {
            formula = null;
            if (string.IsNullOrWhiteSpace(text)) return false;
            text = text.Trim();
            try
            {
                formula = engine.formula.Formula.Deserialize(text.Contains(':') ? text : "linear:" + text);
                return formula.GetAtoms().Count > 0;
            }
            catch (Exception)
            {
                //Note: the reader of formulas throws many kinds of exceptions
                formula = null;
                return false;
            }
        }

        /// <summary>
        /// Nothing is registered if anything is wrong.
        /// </summary>
        /// <param name="errors"> By the name of the field </param>
        public bool TryCreate(out Molecule molecule, out IReadOnlyDictionary<string, string> errors)
        {
            molecule = null;
            var reader = new FormReader();
            errors = reader.Errors;
            var id = reader.ReadText(nameof(Id), Id);
            if (Molecule.IsMolecule(id)) reader.Add(nameof(Id), UiText.IdIsTaken);
            reader.ReadText(nameof(Name), Name);
            reader.ReadText(nameof(Formula), Formula);
            if (!TryReadFormula(Formula, out var formula)) reader.Add(nameof(Formula), UiText.NotAStructure);

            var density = reader.ReadNumber(nameof(Density), Density, 0, UiText.NotAnAmount);
            var boilingPoint = reader.ReadNumber(nameof(BoilingPoint), BoilingPoint, IsBoilingPointInKelvins ? 0 : -ZeroCelsius,
                UiText.NotATemperature);
            var dipoleMoment = reader.ReadWhole(nameof(DipoleMoment), DipoleMoment, 0);
            var specificHeat = reader.ReadNumber(nameof(SpecificHeatCapacity), SpecificHeatCapacity, 0, UiText.NotAnAmount);
            var molarHeat = reader.ReadNumber(nameof(MolarHeatCapacity), MolarHeatCapacity, 0, UiText.NotAnAmount);
            if (specificHeat.HasValue && molarHeat.HasValue) reader.Add(nameof(MolarHeatCapacity), UiText.OnlyOneHeat);
            var latentHeat = reader.ReadNumber(nameof(LatentHeat), LatentHeat, 0, UiText.NotAnAmount);
            var liquidColor = ReadColor(reader, nameof(LiquidColor), LiquidColor);
            var gasColor = ReadColor(reader, nameof(GasColor), GasColor);
            var solidColor = ReadColor(reader, nameof(SolidColor), SolidColor);
            var burningColor = ReadColor(reader, nameof(BurningColor), BurningColor);
            var intensity = reader.ReadNumber(nameof(BurnIntensity), BurnIntensity, 0, UiText.NotAnAmount);
            if (intensity.HasValue && string.IsNullOrWhiteSpace(BurningColor)) reader.Add(nameof(BurningColor), UiText.IsMissing);
            if (!reader.IsFine) return false;

            try
            {
                var builder = Molecule.Builder.Create(false).ID(id).Structure(formula);
                if (density.HasValue) builder.Density(density.Value);
                if (boilingPoint.HasValue)
                    builder.BoilingPointInKelvins(IsBoilingPointInKelvins ? boilingPoint.Value : boilingPoint.Value + ZeroCelsius);
                if (dipoleMoment.HasValue) builder.DipoleMoment(dipoleMoment.Value);
                if (specificHeat.HasValue) builder.SpecificHeatCapacity(specificHeat.Value);
                if (molarHeat.HasValue) builder.MolarHeatCapacity(molarHeat.Value);
                if (latentHeat.HasValue) builder.LatentHeat(latentHeat.Value);
                if (liquidColor.HasValue) builder.Color(ToNumber(liquidColor.Value));
                if (burningColor.HasValue) builder.BurnColor(burningColor.Value, intensity ?? 1);
                if (gasColor.HasValue) builder.GasColor(gasColor.Value);
                if (solidColor.HasValue) builder.SolidColor(solidColor.Value);
                molecule = builder.Tag(Tags).Build();
                return true;
            }
            catch (Exception exception)
            {
                //Note: only the structure can still be wrong, as with ions whose charges do not add up
                reader.Add(nameof(Formula), FormReader.GetReason(exception, id));
                return false;
            }
        }

        private static Color? ReadColor(FormReader reader, string field, string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return null;
            if (ColorUtility.TryParseHtmlString(text.Trim(), out var color)) return color;
            reader.Add(field, UiText.NotAColor);
            return null;
        }

        private static int ToNumber(Color32 color) => color.a << 24 | color.r << 16 | color.g << 8 | color.b;
    }
}
