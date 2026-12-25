using System;
using System.Collections.Generic;
using com.ethnicthv.chemlab.engine.molecule;

namespace com.ethnicthv.chemlab.engine.mixture
{
    /// <summary>
    /// How much the ions of a salt hold the water back. A thin solution only counts how many there are, but in a strong one the small
    /// ions with two charges hold much more, so calcium chloride boils far above 100 degrees. The numbers are osmotic coefficients: how
    /// many times more than their number says the ions hold back.
    /// </summary>
    internal static class SaltWater
    {
        // The moles of water in a kilogram
        private const double WaterMoles = 55.508;

        // Hot water is held less, by this part for each 1/K, and salts that hold it little do not change. Chosen so that calcium chloride
        // boils as in figure 3 of the handbook of Dow, from 20 to 69 parts of the mass, and estimated for all others:
        // https://www.osi-univers.org/IMG/pdf/CalciumChloridHandbook-2.pdf
        private const double MostFading = 450;
        private const double LeastStrength = 1.1;
        private const double FadingStrength = 1.5;

        // Of a salt that is not known: as many particles as there are, but never more than table salt holds back
        private const double MostParticles = 1 / 3.0;

        // The moles in a kilogram of water and the osmotic coefficient, at 25 degrees. Above the last row it stays the same.
        // Calcium chloride: https://srd.nist.gov/jpcrdreprint/1.555551.pdf, table 26. Magnesium chloride and calcium bromide:
        // https://srd.nist.gov/jpcrdreprint/1.555569.pdf. The salts with one charge: https://srd.nist.gov/jpcrdreprint/1.3253108.pdf.
        // Sodium carbonate, at 100 degrees: table 2-25 of https://terpconnect.umd.edu/~nsw/chbe301/chap02.pdf
        private static readonly Dictionary<(Molecule Positive, Molecule Negative), (double Molality, double Strength)[]> Known = new()
        {
            [(Molecules.CalciumIon, Molecules.Chloride)] = new[] { (0.1, 0.852), (0.5, 0.913), (1, 1.045), (2, 1.377), (3, 1.771),
                (4, 2.188), (5, 2.583), (6, 2.894), (7, 3.083), (8, 3.16), (10, 3.177) },
            [(Molecules.CalciumIon, Molecules.Bromide)] = new[] { (0.1, 0.863), (1, 1.127), (2, 1.54), (2.75, 1.903), (4, 2.919), (5, 3.564),
                (5.5, 3.878), (6.25, 4.302), (7, 4.635) },
            [(Molecules.MagnesiumIon, Molecules.Chloride)] = new[] { (0.1, 0.863), (0.3, 0.896), (0.5, 0.947), (1, 1.109), (2, 1.525),
                (3, 2.013), (4, 2.531), (5, 3.065), (5.84, 3.528) },
            [(Molecules.SodiumIon, Molecules.Chloride)] = new[] { (0.1, 0.933), (0.5, 0.921), (1, 0.936), (2, 0.984), (3, 1.045),
                (4, 1.116), (5, 1.191), (6, 1.27) },
            [(Molecules.SodiumIon, Molecules.Bromide)] = new[] { (0.1, 0.935), (0.5, 0.932), (1, 0.957), (2, 1.027), (2.5, 1.068),
                (7, 1.47), (8, 1.547), (9, 1.619) },
            [(Molecules.SodiumIon, Molecules.Nitrate)] = new[] { (0.1, 0.921), (0.5, 0.876), (1, 0.852), (2, 0.826), (3, 0.81),
                (4, 0.798), (5, 0.789) },
            [(Molecules.SodiumIon, Molecules.Carbonate)] = new[] { (1.05, 0.687), (2.36, 0.679), (3.15, 0.689), (4.04, 0.73) },
            [(Molecules.PotassiumIon, Molecules.Chloride)] = new[] { (0.1, 0.927), (0.5, 0.9), (1, 0.898), (2, 0.912), (3, 0.936),
                (4, 0.965), (4.8, 0.99) },
            [(Molecules.PotassiumIon, Molecules.Nitrate)] = new[] { (0.1, 0.906), (0.3, 0.855), (0.5, 0.821), (1, 0.758), (2, 0.667),
                (3, 0.602), (3.5, 0.579) },
            [(Molecules.Ammonium, Molecules.Chloride)] = new[] { (0.1, 0.927), (0.5, 0.9), (1, 0.897), (2, 0.908), (3, 0.926),
                (4, 0.944), (5, 0.96), (7, 0.975) },
            [(Molecules.Ammonium, Molecules.Nitrate)] = new[] { (0.1, 0.912), (0.4, 0.862), (1, 0.82), (2, 0.777), (3, 0.744),
                (5, 0.693), (7, 0.654), (10, 0.612), (15, 0.572), (20, 0.548), (25.95, 0.507) },
            [(Molecules.LithiumIon, Molecules.Chloride)] = new[] { (0.1, 0.94), (0.5, 0.964), (1, 1.02), (2, 1.145), (3, 1.284),
                (4, 1.441), (5, 1.613), (6, 1.794), (7, 1.979), (8, 2.159), (10, 2.48), (12, 2.723), (15, 2.947), (19.2, 3.079) },
            [(Molecules.LithiumIon, Molecules.Nitrate)] = new[] { (0.1, 0.939), (0.5, 0.953), (1, 0.997), (2, 1.089), (3, 1.179),
                (4, 1.264), (5, 1.344), (7, 1.49), (10, 1.66), (13, 1.77), (17, 1.83) },
            [(Molecules.SilverIon, Molecules.Nitrate)] = new[] { (0.1, 0.904), (0.5, 0.812), (1, 0.744), (2, 0.647), (3, 0.577),
                (4, 0.524), (4.5, 0.503) }
        };

        /// <summary>
        /// Find how strongly the ions hold the water back at 25 degrees, and how that fades with heat.
        /// </summary>
        /// <param name="ions"> The moles of each </param>
        /// <param name="particles"> The moles of all of them, for a mole of the liquid </param>
        /// <returns>
        /// The water has e^(-Hold * (1 - Fading * (1/298 K - 1/temperature))) of its vapor pressure
        /// </returns>
        public static (double Hold, double Fading) Find(List<(Molecule Ion, double Moles)> ions, double particles)
        {
            if (particles <= 0) return (0, 0);
            double positive = 0, negative = 0;
            foreach (var (ion, moles) in ions)
            {
                var charge = moles * ion.GetCharge();
                if (charge > 0) positive += charge;
                else negative -= charge;
            }

            var unknown = Math.Log(1 + Math.Min(particles, MostParticles)) / particles;
            if (positive <= 0 || negative <= 0) return (unknown * particles, 0);

            //Note: with several salts, each pair of ions counts as much as there is of it
            double strength = 0, fading = 0;
            foreach (var (ion, moles) in ions)
            {
                if (ion.GetCharge() <= 0) continue;
                foreach (var (other, otherMoles) in ions)
                {
                    if (other.GetCharge() >= 0) continue;
                    var share = moles * ion.GetCharge() / positive * (otherMoles * -other.GetCharge() / negative);
                    if (!Known.TryGetValue((ion, other), out var rows))
                    {
                        strength += share * unknown;
                        continue;
                    }

                    //Note: as if there was only this salt, with as many ions
                    var ionsOfSalt = ion.GetCharge() == -other.GetCharge() ? 2 : ion.GetCharge() - other.GetCharge();
                    var one = GetStrength(rows, particles * WaterMoles / ionsOfSalt);
                    strength += share * one;
                    fading += share * one * MostFading * Math.Clamp((one - LeastStrength) / FadingStrength, 0, 1);
                }
            }

            return (strength * particles, fading / strength);
        }

        private static double GetStrength((double Molality, double Strength)[] rows, double molality)
        {
            var before = (Molality: 0.0, Strength: 1.0);
            foreach (var row in rows)
            {
                if (molality < row.Molality)
                    return before.Strength + (row.Strength - before.Strength) * (molality - before.Molality) / (row.Molality - before.Molality);
                before = row;
            }

            return before.Strength;
        }
    }
}
