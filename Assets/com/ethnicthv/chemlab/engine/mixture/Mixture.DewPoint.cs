using System;
using System.Collections.Generic;
using com.ethnicthv.chemlab.engine.molecule;

namespace com.ethnicthv.chemlab.engine.mixture
{
    // Where steam becomes a liquid
    public partial class Mixture
    {
        private const int MostDewSteps = 60;
        private const double DewPrecision = 0.001;

        // In kelvins, where a dew point is looked for
        private const double ColdestDew = 150;
        private const double HottestDew = 900;

        // The drop has less than this of what hardly dissolves in it
        private const double SmallestDropPart = 1E-9;

        /// <summary>
        /// The temperature at which the first drop of this gas condenses, as a thermometer in the head of a still shows it. All of the
        /// content is taken as a gas. Gases that stay one make it colder, as the steam has only a part of the pressure then.
        /// </summary>
        /// <param name="pressure"> Of the whole gas, in atmospheres </param>
        /// <returns> In kelvins, <see cref="float.NaN"/> if nothing in it can condense </returns>
        public float GetDewPoint(float pressure = 1)
        {
            var all = 0.0;
            var steam = new List<(Molecule Molecule, double Pressure)>();
            foreach (var moles in _mixtureComposition.Values) all += Math.Max(0, moles);
            if (all <= 0 || pressure <= 0) return float.NaN;

            foreach (var (molecule, moles) in _mixtureComposition)
            {
                if (moles > 0 && molecule.BoilsWithOthers && AcidFumes.Find(molecule) == null) steam.Add((molecule, moles / all * pressure));
            }

            var highest = double.NaN;
            //Note: of oil and water the first drop is only one of them, so each is tried
            for (var i = 0; i < steam.Count; i++) highest = Highest(highest, FindDewPoint(steam, i));

            var water = GetMoles(Molecules.Water) / all * pressure;
            foreach (var acid in AcidFumes.All)
            {
                var part = GetMoles(acid.Acid) / all * pressure;
                if (part > 0) highest = Highest(highest, FindAcidDewPoint(acid, part, water));
            }

            return (float)highest;
        }

        private static double Highest(double one, double other)
        {
            if (double.IsNaN(one)) return other;
            return double.IsNaN(other) ? one : Math.Max(one, other);
        }

        // The content of the drop and its temperature depend on each other, so both are found step by step
        private static double FindDewPoint(List<(Molecule Molecule, double Pressure)> steam, int first)
        {
            var parts = new double[steam.Count];
            var strengths = new double[steam.Count];
            parts[first] = 1;
            var temperature = double.NaN;
            for (var step = 0; step < MostDewSteps; step++)
            {
                FindStrengths(steam, parts, strengths);
                var next = Solve(kelvins =>
                {
                    var sum = 0.0;
                    for (var i = 0; i < steam.Count; i++) sum += GetDropPart(i, kelvins);
                    return 1 - sum;
                });
                if (double.IsNaN(next)) return next;

                var change = Math.Abs(next - temperature);
                temperature = next;
                for (var i = 0; i < parts.Length; i++) parts[i] = (parts[i] + GetDropPart(i, temperature)) / 2;
                if (change < DewPrecision) break;
            }

            return temperature;

            double GetDropPart(int i, double kelvins) => steam[i].Pressure / (strengths[i] * steam[i].Molecule.GetVaporPressure(kelvins));
        }

        // How much more each wants to leave the drop than its part of it says
        private static void FindStrengths(List<(Molecule Molecule, double Pressure)> steam, double[] parts, double[] strengths)
        {
            double sizes = 0, water = 0, repulsion = 0;
            for (var i = 0; i < parts.Length; i++)
            {
                var attraction = Attraction.Get(steam[i].Molecule);
                var size = Math.Max(SmallestDropPart, parts[i]) * attraction.Size;
                sizes += size;
                repulsion += size * attraction.Repulsion;
                if (attraction.Repulsion == 0) water += size;
            }

            for (var i = 0; i < parts.Length; i++) strengths[i] = Attraction.Get(steam[i].Molecule).GetStrength(water / sizes, repulsion / sizes);
        }

        /// <param name="pressure"> Of the acid </param>
        /// <param name="water"> The pressure of the steam </param>
        private static double FindAcidDewPoint(AcidFumes acid, double pressure, double water)
        {
            return Solve(kelvins =>
            {
                //Note: the drop has as much acid as the water in it allows
                var part = acid.FindPart(water / Molecules.Water.GetVaporPressure(kelvins), kelvins);
                return double.IsNaN(part) ? -1 : acid.GetPressure(part, kelvins) - pressure;
            });
        }

        /// <param name="difference"> Below 0 when it is too cold, and it only grows </param>
        private static double Solve(Func<double, double> difference)
        {
            var (low, high) = (ColdestDew, HottestDew);
            if (difference(high) < 0 || difference(low) > 0) return double.NaN;
            while (high - low > DewPrecision / 10)
            {
                var middle = (low + high) / 2;
                if (difference(middle) < 0) low = middle;
                else high = middle;
            }

            return (low + high) / 2;
        }
    }
}
