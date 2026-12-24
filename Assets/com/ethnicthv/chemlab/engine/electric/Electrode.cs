using System;
using System.Collections.Generic;
using com.ethnicthv.chemlab.engine.molecule;

namespace com.ethnicthv.chemlab.engine.electric
{
    /// <summary>
    /// A rod that brings a current into a liquid. The metals on it can dissolve, and others can cover it.
    /// </summary>
    public sealed class Electrode
    {
        // How many volts more than it should take the bubbles of hydrogen need, as they do not like to grow on most metals.
        // Published for a small current of 1 mA for each square centimeter, only the one of zinc is estimated
        private static readonly Dictionary<Molecule, double> HydrogenOvervoltages = new()
        {
            { Molecules.Iron, 0.4 }, { Molecules.Copper, 0.5 }, { Molecules.Silver, 0.59 }, { Molecules.Zinc, 0.7 }
        };

        private const double GraphiteOvervoltage = 0.47;
        private const double UsualOvervoltage = 0.45;

        private readonly Dictionary<Molecule, double> _metals = new();

        private Electrode()
        {
        }

        /// <summary> It carries the current, but never changes itself </summary>
        public static Electrode CreateGraphite()
        {
            return new Electrode();
        }

        public static Electrode Create(Molecule metal, double moles)
        {
            if (!metal.IsSolid() || metal.IsSalt || moles <= 0) throw new ArgumentException("An electrode has to be made of a metal");
            var electrode = new Electrode();
            electrode.Add(metal, moles);
            return electrode;
        }

        //Note: a current changes so little in a tick that a float would not notice
        /// <summary> In moles, with the ones that cover it. Graphite is not counted </summary>
        public IReadOnlyDictionary<Molecule, double> Metals => _metals;

        internal double HydrogenOvervoltage
        {
            get
            {
                //Note: the bubbles grow where it is the easiest
                var lowest = double.MaxValue;
                foreach (var metal in _metals.Keys) lowest = Math.Min(lowest, HydrogenOvervoltages.GetValueOrDefault(metal, UsualOvervoltage));
                return _metals.Count == 0 ? GraphiteOvervoltage : lowest;
            }
        }

        public double GetMoles(Molecule metal)
        {
            return _metals.GetValueOrDefault(FindSame(metal));
        }

        internal void Add(Molecule metal, double moles)
        {
            metal = FindSame(metal);
            var sum = _metals.GetValueOrDefault(metal) + moles;
            if (sum > 0) _metals[metal] = sum;
            else _metals.Remove(metal);
        }

        //Note: a metal that is not registered can be there as another object
        private Molecule FindSame(Molecule metal)
        {
            if (!metal.IsNovel() || _metals.ContainsKey(metal)) return metal;
            foreach (var other in _metals.Keys)
            {
                if (other.GetFullID() == metal.GetFullID()) return other;
            }

            return metal;
        }
    }
}
