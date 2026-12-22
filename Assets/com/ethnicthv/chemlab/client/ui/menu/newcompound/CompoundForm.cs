using System;
using com.ethnicthv.chemlab.engine.api.molecule;
using com.ethnicthv.chemlab.engine.formula;
using com.ethnicthv.chemlab.engine.molecule;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.ui.menu.newcompound
{
    /// <summary>
    /// The texts typed in the new compound form. Checks them and prepares the Molecule they describe.
    /// </summary>
    public class CompoundForm
    {
        public string Id;
        public string Name;
        public Formula Formula;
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
        /// Nothing is registered until the builder is built.
        /// </summary>
        public bool TryCreateBuilder(out Molecule.Builder builder, out string error)
        {
            builder = null;
            error = null;

            if (string.IsNullOrEmpty(Id) || string.IsNullOrEmpty(Name))
            {
                error = "Invalid id or name";
                return false;
            }

            if (Formula == null)
            {
                error = "Invalid formula";
                return false;
            }

            if (!TryReadPositive(Density, "density", out var density, ref error) ||
                !TryReadPositive(SpecificHeatCapacity, "specific heat capacity", out var shc, ref error) ||
                !TryReadPositive(MolarHeatCapacity, "molar heat capacity", out var mhc, ref error) ||
                !TryReadPositive(LatentHeat, "latent heat", out var lh, ref error)) return false;

            builder = Molecule.Builder.Create(false).ID(Id).TranslationKey(Id).Structure(Formula);

            if (density.HasValue) builder.Density(density.Value);

            if (float.TryParse(BoilingPoint, out var boilingPoint))
            {
                if (IsBoilingPointInKelvins) builder.BoilingPointInKelvins(boilingPoint);
                else builder.BoilingPoint(boilingPoint);
            }

            if (int.TryParse(DipoleMoment, out var dipoleMoment)) builder.DipoleMoment(dipoleMoment);
            if (shc.HasValue) builder.SpecificHeatCapacity(shc.Value);
            if (mhc.HasValue) builder.MolarHeatCapacity(mhc.Value);
            if (lh.HasValue) builder.LatentHeat(lh.Value);

            AddColors(builder);
            builder.Tag(Tags);
            return true;
        }

        private void AddColors(Molecule.Builder builder)
        {
            if (ColorUtility.TryParseHtmlString(LiquidColor, out var liquidColor))
            {
                //Note: convert Unity Color to int
                Color32 c = liquidColor;
                builder.Color(c.a << 24 | c.r << 16 | c.g << 8 | c.b);
            }

            if (ColorUtility.TryParseHtmlString(BurningColor, out var burningColor))
            {
                if (!float.TryParse(BurnIntensity, out var burnIntensity)) burnIntensity = 1f;
                builder.BurnColor(burningColor, burnIntensity);
            }

            if (ColorUtility.TryParseHtmlString(GasColor, out var gasColor)) builder.GasColor(gasColor);
            if (ColorUtility.TryParseHtmlString(SolidColor, out var solidColor)) builder.SolidColor(solidColor);
        }

        /// <summary>
        /// Read an optional field: null if it is left blank, false if it is filled with anything but a positive number.
        /// </summary>
        private static bool TryReadPositive(string text, string fieldName, out float? value, ref string error)
        {
            value = null;
            if (string.IsNullOrEmpty(text)) return true;
            if (!float.TryParse(text, out var parsed) || !(parsed > 0))
            {
                error = "Invalid " + fieldName;
                return false;
            }

            value = parsed;
            return true;
        }
    }
}
