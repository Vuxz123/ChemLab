using System.Collections.Generic;
using System.Globalization;
using System.Linq;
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
            Formula = molecule.GetSerlializedMolecularFormula(true, true);
            Charge = charge.Length == 0 ? "0" : charge;
            Mass = Write(molecule.GetMass());
            Density = Write(molecule.GetDensity());
            BoilingKelvin = isKnown ? Write(boilingPoint) : UiText.NotAvailable;
            BoilingCelsius = isKnown ? Write(boilingPoint - ZeroCelsius) : UiText.NotAvailable;
            IsSolid = molecule.IsSolid();
            Tags = molecule.GetTags().Select(tag => tag.ToString()).OrderBy(tag => tag).ToList();
        }

        public static CompoundDetails Of(Molecule molecule) => new(molecule);

        private static string Write(float number)
        {
            return number.ToString("F2", CultureInfo.InvariantCulture);
        }
    }
}
