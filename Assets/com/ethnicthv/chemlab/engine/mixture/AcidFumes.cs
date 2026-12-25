using System;
using com.ethnicthv.chemlab.engine.reaction;

namespace com.ethnicthv.chemlab.engine.mixture
{
    /// <summary>
    /// The hydrogen chloride above hydrochloric acid. In the water it is all ions, but a concentrated acid lets it go.
    /// </summary>
    internal static class AcidFumes
    {
        // In torr at 20 degrees, for 1, 2, 3... moles in a kilogram of water. The last one is for 15.88. Table A2 of
        // https://ordspub.epa.gov/ords/guideme_ext/guideme_ext/guideme/file/hydrochloric%20acid.pdf
        private static readonly double[] Pressures =
        {
            1.49E-4, 9.44E-4, 3.51E-3, 0.0114, 0.0333, 0.0903, 0.231, 0.563, 1.295, 2.83, 5.86, 11.75, 22.25, 41.1, 72.2, 114.8
        };

        // The same for the steam: what is left of the pressure of pure water, from the total pressures in that table
        private static readonly double[] WaterParts =
        {
            0.957, 0.917, 0.865, 0.803, 0.736, 0.668, 0.598, 0.533, 0.471, 0.412, 0.358, 0.311, 0.271, 0.234, 0.2, 0.182
        };

        /// <summary> Of a stronger acid nothing is known here, so it counts as this one </summary>
        public const double LastMolality = 15.88;
        private const double TableTemperature = 293.15;
        private const double TorrPerAtmosphere = 760;

        // In kJ for a mole, from the columns of 20 and 30 degrees of the same table: less heat for a concentrated acid
        private const double ThinEnthalpy = 73;
        private const double EnthalpyChange = -1.8;

        /// <param name="molality"> In moles for a kilogram of water </param>
        /// <returns> In atmospheres, 0 for a thin acid </returns>
        public static double GetPressure(double molality, double temperature)
        {
            if (molality < 1) return 0;
            var (index, part) = FindRow(molality);
            var torr = Pressures[index - 1] * Math.Pow(Pressures[index] / Pressures[index - 1], part);
            return torr / TorrPerAtmosphere *
                   Math.Exp(GetEnthalpy(molality) / ReactionEnergy.GasConstant * (1 / TableTemperature - 1 / temperature));
        }

        /// <returns> Which part of its vapor pressure the water in the acid still has. The acid holds it more than a salt does </returns>
        public static double GetWaterPart(double molality)
        {
            if (molality < 1) return 1 + molality * (WaterParts[0] - 1);
            var (index, part) = FindRow(molality);
            return WaterParts[index - 1] + (WaterParts[index] - WaterParts[index - 1]) * part;
        }

        // The row after the one for this molality, and how far it is on the way there
        private static (int Index, double Part) FindRow(double molality)
        {
            molality = Math.Min(molality, LastMolality);
            var index = Math.Min((int)molality, Pressures.Length - 1);
            var next = index + 1 == Pressures.Length ? LastMolality : index + 1;
            return (index, (molality - index) / (next - index));
        }

        /// <returns> The heat that a mole takes when it leaves, in kJ </returns>
        public static double GetEnthalpy(double molality)
        {
            return ThinEnthalpy + EnthalpyChange * Math.Min(molality, LastMolality);
        }
    }
}
