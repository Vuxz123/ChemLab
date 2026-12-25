using System;
using System.Globalization;

namespace com.ethnicthv.chemlab.client.ui.notebook
{
    /// <summary>
    /// Amounts that players read.
    /// </summary>
    public static class Amount
    {
        // Containers count in liters, players in milliliters
        private const float PerLiter = 1000;

        // In milliliters, what is lost when an amount is shown with two decimals
        private const float Rounding = 0.01f;

        // Less than this is only written as traces
        private const float FewestMoles = 1e-8f;

        /// <returns> Milliliters, never more than there are </returns>
        public static string WriteVolume(float liters)
        {
            var milliliters = Math.Floor((double)liters * PerLiter / Rounding + 1e-3) * Rounding;
            return Math.Max(0, milliliters).ToString("0.##", CultureInfo.InvariantCulture) + " mL";
        }

        /// <returns> Three digits in the unit that fits, as "250 mmol" </returns>
        public static string WriteMoles(float moles)
        {
            if (moles < FewestMoles) return UiText.Traces;
            //Note: rounded first, so that 0.9999 mol does not become 1000 mmol
            var digits = 2 - (int)Math.Floor(Math.Log10(moles));
            var scale = Math.Pow(10, digits);
            var rounded = Math.Round(moles * scale) / scale;
            var (amount, unit) = rounded >= 1 ? (rounded, "mol") : rounded >= 1e-3 ? (rounded * 1e3, "mmol") : (rounded * 1e6, "µmol");
            return amount.ToString("0.####", CultureInfo.InvariantCulture) + " " + unit;
        }
    }
}
