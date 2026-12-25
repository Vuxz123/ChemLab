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

        private const double LastMolality = 15.88;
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
            molality = Math.Min(molality, LastMolality);
            var index = Math.Min((int)molality, Pressures.Length - 1);
            var next = index + 1 == Pressures.Length ? LastMolality : index + 1;
            var part = (molality - index) / (next - index);
            var torr = Pressures[index - 1] * Math.Pow(Pressures[index] / Pressures[index - 1], part);
            return torr / TorrPerAtmosphere *
                   Math.Exp(GetEnthalpy(molality) / ReactionEnergy.GasConstant * (1 / TableTemperature - 1 / temperature));
        }

        /// <returns> The heat that a mole takes when it leaves, in kJ </returns>
        public static double GetEnthalpy(double molality)
        {
            return ThinEnthalpy + EnthalpyChange * Math.Min(molality, LastMolality);
        }
    }
}
