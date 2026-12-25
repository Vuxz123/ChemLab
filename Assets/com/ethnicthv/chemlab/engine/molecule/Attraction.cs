using System;
using System.Collections.Concurrent;
using System.Collections.Generic;

namespace com.ethnicthv.chemlab.engine.molecule
{
    /// <summary>
    /// How much a liquid and water push each other out, so that they boil at a lower temperature together. It is the equation of
    /// van Laar, for more than two liquids at once.
    /// </summary>
    public readonly struct Attraction
    {
        // Of very little of an organic molecule in water, from its partition. Estimated: fits the handbook values of ethanol (about 4),
        // acetone (7) and benzene (2500), which were not looked up again
        private const double ActivityOfPartition = 1.15;
        private const double ActivityStart = 1;

        private static readonly Attraction Water = new(1, 0);

        private static readonly Dictionary<Molecule, Attraction> Measured = new()
        {
            //Note: from Perry's Chemical Engineers' Handbook, as in https://en.wikipedia.org/wiki/Van_Laar_equation
            { Molecules.Ethanol, FromVanLaar(1.6798, 0.9227) }, { Molecules.Acetone, FromVanLaar(2.1041, 1.5555) },
            //Note: calculated from the measured boiling points in https://en.wikipedia.org/wiki/Methanol_(data_page)
            { Molecules.Methanol, FromVanLaar(0.94, 0.6) },
            //Note: calculated from the azeotropes in https://en.wikipedia.org/wiki/Azeotrope_tables
            { Molecules.Propanol, FromVanLaar(2.5073, 1.1461) }, { Molecules.Isopropanol, FromVanLaar(2.1398, 1.1295) },
            //Note: estimated, as it has no azeotrope. Its vapor is in pairs, which this does not know
            { Molecules.AceticAcid, FromVanLaar(0.35, 0.2) }
        };

        // How many molecules of water an organic liquid takes for each of its own when there is a layer of water. From the upper layer
        // of its azeotrope: https://en.wikipedia.org/wiki/Azeotrope_tables. Less than a hundredth is left out
        private static readonly Dictionary<Molecule, double> WaterInOil = new() { { Molecules.EthylAcetate, 0.167 } };

        private static readonly ConcurrentDictionary<Molecule, Attraction> Known = new();

        /// <summary> Of a molecule, compared to one of water </summary>
        public readonly double Size;

        /// <summary> 0 for water itself and all that mixes with it as if it was water </summary>
        public readonly double Repulsion;

        private Attraction(double size, double repulsion)
        {
            (Size, Repulsion) = (size, repulsion);
        }

        private static Attraction FromVanLaar(double molecule, double water)
        {
            return new Attraction(molecule / water, water);
        }

        public static Attraction Get(Molecule molecule)
        {
            return Known.GetOrAdd(molecule, key => Measured.TryGetValue(key, out var measured) ? measured : Estimate(key));
        }

        /// <summary>
        /// How much more it wants to leave the liquid than its part of it says.
        /// </summary>
        /// <param name="water"> The part of the water, by size </param>
        /// <param name="repulsion"> The average of the whole liquid, by size </param>
        public double GetStrength(double water, double repulsion)
        {
            return Math.Exp(Repulsion == 0 ? repulsion * (1 - water) : Size * water * (Repulsion - repulsion));
        }

        /// <returns> For each molecule, 0 if it is not known or nearly nothing </returns>
        public static double GetWaterInOil(Molecule molecule)
        {
            return WaterInOil.GetValueOrDefault(molecule);
        }

        private static Attraction Estimate(Molecule molecule)
        {
            var partition = Partition.Get(molecule);
            if (partition <= Partition.OnlyInWater) return Water;
            //Note: estimated, between the length and the surface of a molecule
            var size = Math.Sqrt(Molecules.Water.GetPureConcentration() / molecule.GetPureConcentration());
            return new Attraction(size, Math.Max(0, ActivityOfPartition * partition + ActivityStart) * Math.Log(10) / size);
        }
    }
}
