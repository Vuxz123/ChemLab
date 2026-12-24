using System;
using System.Collections.Generic;
using com.ethnicthv.chemlab.engine.molecule;

namespace com.ethnicthv.chemlab.engine.mixture
{
    public partial class Mixture
    {
        // How well each ion carries a current in much water at 25 degrees, in S.cm2 for a mole of charges
        private static readonly Dictionary<Molecule, double> Mobilities = new()
        {
            { Molecules.SodiumIon, 50.1 }, { Molecules.PotassiumIon, 73.5 }, { Molecules.Ammonium, 73.4 },
            { Molecules.SilverIon, 61.9 }, { Molecules.MagnesiumIon, 53 }, { Molecules.CalciumIon, 59.5 },
            { Molecules.BariumIon, 63.6 }, { Molecules.Copper2Ion, 55 }, { Molecules.ZincIon, 53.7 },
            { Molecules.Iron2Ion, 54 }, { Molecules.Iron3Ion, 68 }, { Molecules.Chloride, 76.3 }, { Molecules.Sulfite, 36 }, { Molecules.Hydrogensulfite, 50 }, { Molecules.Bromide, 78.1 },
            { Molecules.Nitrate, 71.4 }, { Molecules.Sulfate, 80 }, { Molecules.Hydrogensulfate, 50 },
            { Molecules.Carbonate, 71.7 }, { Molecules.Hydrogencarbonate, 44.3 }, { Molecules.Acetate, 40.9 }
        };

        private const double ProtonMobility = 349.8;
        private const double HydroxideMobility = 198.6;
        private const double UsualMobility = 50;

        // Many ions slow each other down
        private const double Crowding = 0.35;

        // Warm water is thinner, for each kelvin
        private const double WarmMobility = 0.02;

        /// <summary>
        /// How well the liquid carries a current, in S/cm. It is 0 if there is not enough water.
        /// </summary>
        public double GetConductivity()
        {
            if (!TryGetPH(out var ph)) return 0;

            //Note: these are there even in pure water
            var protons = Math.Pow(10, -ph);
            var hydroxides = GetWaterProduct(_temperature) / protons;
            var sum = protons * ProtonMobility + hydroxides * HydroxideMobility;
            var strength = protons + hydroxides;

            var waterVolume = GetWaterVolume();
            foreach (var (molecule, moles) in _mixtureComposition)
            {
                if (!molecule.IsIon() || molecule == Molecules.Proton || molecule == Molecules.Hydroxide) continue;
                var charge = Math.Abs(molecule.GetCharge());
                var concentration = moles / waterVolume;
                sum += charge * concentration * Mobilities.GetValueOrDefault(molecule, UsualMobility);
                strength += charge * charge * concentration;
            }

            var warmth = Math.Max(0, 1 + WarmMobility * (_temperature - 298.15));
            return warmth * sum / 1000 / (1 + Crowding * Math.Sqrt(strength / 2));
        }

        /// <summary>
        /// Half of the ions in a liter of water, each with the square of its charge. 0 if there is no water.
        /// </summary>
        public double GetIonicStrength()
        {
            var waterVolume = GetWaterVolume();
            if (waterVolume <= 0) return 0;

            var strength = 0.0;
            foreach (var (molecule, moles) in _mixtureComposition)
            {
                if (molecule.IsIon()) strength += moles * molecule.GetCharge() * molecule.GetCharge();
            }

            return strength / waterVolume / 2;
        }

        /// <summary>
        /// The moles of a Molecule for a liter of liquid water, 0 if there is no water.
        /// </summary>
        public double GetConcentration(Molecule molecule)
        {
            var waterVolume = GetWaterVolume();
            return waterVolume <= 0 ? 0 : GetMoles(FindSame(molecule)) / waterVolume;
        }

        //Note: a Molecule that is not registered can be there as another object
        internal Molecule FindSame(Molecule molecule)
        {
            if (!molecule.IsNovel() || _mixtureComposition.ContainsKey(molecule)) return molecule;
            foreach (var other in _mixtureComposition.Keys)
            {
                if (other.IsNovel() && other.GetFullID() == molecule.GetFullID()) return other;
            }

            return molecule;
        }
    }
}
