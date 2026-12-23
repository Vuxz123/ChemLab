using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.formula;

namespace com.ethnicthv.chemlab.engine.molecule
{
    /// <summary>
    /// Estimates how much entropy a salt gains when it dissolves. The one of the ions in water is published, and the one of
    /// the crystal is the sum of what each ion usually adds to it (the rule of Latimer).
    /// <para>
    /// With the solubility, this gives the heat of dissolving, usually 10 to 20 kJ from the measured one. Salts that
    /// take water into their crystal, as magnesium chloride, give more heat than that.
    /// </para>
    /// </summary>
    internal static class SaltEntropies
    {
        // Of ammonium in a crystal, the others come from their mass
        private const double Ammonium = 53;

        // All in J/(mol.K)
        private static readonly Dictionary<string, double> PositiveIons = new (string Code, double InWater)[]
        {
            ("Li^1", 12.2), ("Na^1", 58.5), ("K^1", 101.2), ("Rb^1", 121.8), ("Cs^1", 132.1), ("Ag^1", 73.5),
            ("N^1", 111.2), ("Mg^2", -137), ("Ca^2", -56.2), ("Sr^2", -31.5), ("Ba^2", 9.6), ("Mn^2", -73.6),
            ("Fe^2", -137.7), ("Co^2", -113), ("Ni^2", -128.9), ("Cu^2", -98), ("Zn^2", -109.8), ("Cd^2", -72.8),
            ("Sn^2", -16.7), ("Pb^2", 18.5), ("Hg^2", -36.2), ("Al^3", -325), ("Fe^3", -315.9)
        }.ToDictionary(ion => Write(ion.Code), ion => ion.InWater);

        // In a crystal, a negative ion adds less when the positive one has more charges: 1, 2 or 3
        private static readonly Dictionary<string, (double InWater, double[] InCrystal)> NegativeIons =
            new (string Code, double InWater, double[] InCrystal)[]
            {
                ("HO^-1", -10.9, new double[] { 21, 19, 13 }), ("F^-1", -13.8, new double[] { 23, 20, 17 }),
                ("Cl^-1", 56.6, new double[] { 42, 34, 29 }), ("Br^-1", 82.6, new double[] { 54, 47, 42 }),
                ("I^-1", 106.5, new double[] { 61, 57, 53 }), ("S^-2", -14.6, new double[] { 21, 21, 5 }),
                ("O^-1N^1(=O)O^-1", 146.7, new double[] { 90, 75, 60 }),
                ("O^-1S(=O)(=O)O^-1", 18.5, new double[] { 92, 72, 57 }),
                ("O^-1C(=O)O^-1", -50, new double[] { 64, 48, 35 })
            }.ToDictionary(ion => Write(ion.Code), ion => (ion.InWater, ion.InCrystal));

        /// <returns> In kJ/(mol.K), null if one of the ions is not known or if there are more than two kinds </returns>
        public static double? FindDissolutionEntropy(IReadOnlyList<(Molecule Ion, int Count)> ions)
        {
            if (ions.Count != 2) return null;

            var (positive, positiveCount) = ions[0].Ion.GetCharge() > 0 ? ions[0] : ions[1];
            var (negative, negativeCount) = ions[0].Ion.GetCharge() > 0 ? ions[1] : ions[0];
            if (!PositiveIons.TryGetValue(positive.GetFormula().Serialize(), out var positiveInWater) ||
                !NegativeIons.TryGetValue(negative.GetFormula().Serialize(), out var other)) return null;

            var positiveInCrystal = positive.GetAtoms().Count > 1 ? Ammonium : 12.47 * Math.Log(positive.GetMass()) - 3.9;
            var gained = positiveCount * (positiveInWater - positiveInCrystal) +
                         negativeCount * (other.InWater - other.InCrystal[positive.GetCharge() - 1]);
            return gained / 1000;
        }

        private static string Write(string code)
        {
            return Formula.Deserialize("linear:" + code).Serialize();
        }
    }
}
