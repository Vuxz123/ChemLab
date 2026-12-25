using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using com.ethnicthv.chemlab.client.api.core;
using com.ethnicthv.chemlab.client.core.game;
using com.ethnicthv.chemlab.engine.api.molecule;
using com.ethnicthv.chemlab.engine.equation;
using com.ethnicthv.chemlab.engine.molecule;

namespace com.ethnicthv.chemlab.client.ui.notebook
{
    /// <summary>
    /// What the notebook writes about a molecule.
    /// </summary>
    public readonly struct CompoundDetails
    {
        /// <summary> Ions and salts have at least this one, as they never boil in the laboratory </summary>
        public const float UnknownBoilingPoint = 1e10f;

        private const float ZeroCelsius = 273.15f;

        public string Structure { get; }
        public string Formula { get; }
        public string Charge { get; }
        public string Mass { get; }
        public string Density { get; }
        public string BoilingKelvin { get; }
        public string BoilingCelsius { get; }
        public bool IsSolid { get; }
        public IReadOnlyList<string> Tags { get; }

        private CompoundDetails(Molecule molecule)
        {
            var boilingPoint = molecule.GetBoilingPoint();
            var isKnown = boilingPoint < UnknownBoilingPoint;
            var charge = molecule.GetSerializedCharge(false);
            Structure = molecule.GetFrownsCode();
            Formula = WriteFormula(molecule);
            Charge = charge.Length == 0 ? "0" : charge;
            Mass = Write(molecule.GetMass());
            Density = Write(molecule.GetDensity());
            BoilingKelvin = isKnown ? Write(boilingPoint) : UiText.NotAvailable;
            BoilingCelsius = isKnown ? Write(boilingPoint - ZeroCelsius) : UiText.NotAvailable;
            IsSolid = molecule.IsSolid();
            Tags = molecule.GetTags().Select(tag => WriteTag(tag)).OrderBy(tag => tag).ToList();
        }

        public static CompoundDetails Of(Molecule molecule) => new(molecule);

        /// <summary>
        /// For a text that does not know rich tags. A new substance has a formula instead of a name.
        /// </summary>
        public static string WriteName(ITranslator translator, IMolecule molecule)
        {
            return Regex.Replace(MoleculeNames.Get(translator, molecule), "</?su[bp]>", "");
        }

        /// <summary>
        /// With small numbers and the charge, for a text that knows rich tags.
        /// </summary>
        public static string WriteFormula(Molecule molecule)
        {
            var charge = molecule.GetSerializedCharge(false);
            var formula = TextbookFormula.Format(TextbookFormula.Write(molecule));
            return charge.Length == 0 ? formula : $"{formula}<sup>{charge}</sup>";
        }

        /// <summary> "AcutelyToxic" becomes "Acutely toxic" </summary>
        public static string WriteTag(MoleculeTag tag)
        {
            return Regex.Replace(tag.ToString(), "(?<=[a-z])[A-Z]", letter => " " + letter.Value.ToLowerInvariant());
        }

        private static string Write(float number)
        {
            return number.ToString("F2", CultureInfo.InvariantCulture);
        }
    }
}
