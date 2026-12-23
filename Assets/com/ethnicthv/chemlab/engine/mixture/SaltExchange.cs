using System;
using System.Collections.Generic;
using com.ethnicthv.chemlab.engine.molecule;

namespace com.ethnicthv.chemlab.engine.mixture
{
    /// <summary>
    /// A solid salt that becomes another one with the same ion, as silver chloride with bromide. There is so little of
    /// that ion in the water that it would take hours to go through it.
    /// </summary>
    internal sealed class SaltExchange
    {
        // In moles for a liter of water, the other salts dissolve fast enough
        private const double MaxSolubility = 0.01;
        private const int BisectionSteps = 60;

        public readonly SaltBalance From;
        public readonly SaltBalance To;

        /// <summary> The moles of the new salt for each mole of the old one </summary>
        public readonly double Ratio;

        /// <summary> The ion that leaves the old salt and the one that enters the new salt, by their index </summary>
        public readonly int Leaving;

        public readonly int Entering;

        private SaltExchange(SaltBalance from, SaltBalance to, int leaving, int entering)
        {
            From = from;
            To = to;
            Leaving = leaving;
            Entering = entering;
            Ratio = from.Counts[1 - leaving] / (double)to.Counts[1 - entering];
        }

        public static List<SaltExchange> FindAll(List<SaltBalance> salts)
        {
            var exchanges = new List<SaltExchange>();
            foreach (var from in salts)
            {
                foreach (var to in salts)
                {
                    if (from == to || !CanExchange(from) || !CanExchange(to)) continue;

                    for (var i = 0; i < 2; i++)
                    {
                        var shared = Array.IndexOf(to.Parts, from.Parts[1 - i]);
                        if (shared >= 0) exchanges.Add(new SaltExchange(from, to, i, 1 - shared));
                    }
                }
            }

            return exchanges;
        }

        private static bool CanExchange(SaltBalance balance)
        {
            return balance.Parts.Length == 2 && balance.Solubility < MaxSolubility;
        }

        /// <summary>
        /// How much of the old salt has to change until both can be in the same water.
        /// </summary>
        public double FindMolesToChange(Mixture mixture, double waterVolume)
        {
            double low = 0;
            var high = Math.Min(mixture.GetMoles(From.Salt),
                mixture.GetMoles(To.Parts[Entering]) / (To.Counts[Entering] * Ratio));
            if (high <= 0 || !IsNewSaltBetter(mixture, waterVolume, 0)) return 0;
            if (IsNewSaltBetter(mixture, waterVolume, high)) return high;

            for (var i = 0; i < BisectionSteps; i++)
            {
                var middle = (low + high) / 2;
                if (IsNewSaltBetter(mixture, waterVolume, middle)) low = middle;
                else high = middle;
            }

            return low;
        }

        //Note: compares the concentration of the shared ion that each of the salts allows
        private bool IsNewSaltBetter(Mixture mixture, double waterVolume, double changed)
        {
            var old = GetSharedLogarithm(From, Leaving, SaltBalance.GetConcentration(mixture, From.Parts[Leaving],
                waterVolume, From.Counts[Leaving] * changed));
            var other = GetSharedLogarithm(To, Entering, SaltBalance.GetConcentration(mixture, To.Parts[Entering],
                waterVolume, -To.Counts[Entering] * Ratio * changed));
            return other < old;
        }

        private static double GetSharedLogarithm(SaltBalance balance, int otherIon, double otherConcentration)
        {
            return (Math.Log(balance.Salt.SolubilityProduct) - balance.Counts[otherIon] * Math.Log(otherConcentration)) /
                   balance.Counts[1 - otherIon];
        }
    }
}
