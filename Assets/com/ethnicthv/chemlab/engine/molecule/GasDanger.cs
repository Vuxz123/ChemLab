using System;
using System.Collections.Generic;
using com.ethnicthv.chemlab.engine.api.element;
using com.ethnicthv.chemlab.engine.api.molecule;
using com.ethnicthv.chemlab.engine.reaction;

namespace com.ethnicthv.chemlab.engine.molecule
{
    /// <summary>
    /// What the air does to whoever breathes it, and whether it burns. The numbers are for one atmosphere.
    /// </summary>
    public static class GasDanger
    {
        // In parts of a million. The first one is the value of NIOSH from which one has to flee at once (IDLH), the second the one
        // for a working day (REL), or the ceiling or short limit where there is no other. The first one of acetone is there because it
        // could burn. The ones of sulfuric acid are calculated from milligrams: https://www.cdc.gov/niosh/npg/npgdcas.html
        private static readonly Dictionary<Molecule, (double Deadly, double Day)> HarmLimits = new()
        {
            { Molecules.Chlorine, (10, 0.5) }, { Molecules.HydrogenSulfide, (100, 10) }, { Molecules.SulfurDioxide, (100, 2) },
            { Molecules.NitrogenDioxide, (13, 1) }, { Molecules.NitricOxide, (100, 25) }, { Molecules.CarbonMonoxide, (1200, 35) },
            { Molecules.Ammonia, (300, 25) }, { Molecules.HydrochloricAcid, (50, 5) }, { Molecules.HydrobromicAcid, (30, 3) },
            { Molecules.Bromine, (3, 0.1) }, { Molecules.Iodine, (2, 0.1) }, { Molecules.Benzene, (500, 0.1) },
            { Molecules.Toluene, (500, 100) }, { Molecules.Aniline, (100, 5) }, { Molecules.Phenol, (250, 5) },
            { Molecules.Chloroform, (500, 2) }, { Molecules.CarbonDioxide, (40000, 5000) }, { Molecules.Methanol, (6000, 200) },
            { Molecules.Acetone, (2500, 250) }, { Molecules.AceticAcid, (50, 10) }, { Molecules.NitricAcid, (25, 2) },
            { Molecules.SulfuricAcid, (3.7, 0.25) }
        };

        // Estimated for the other gases that are marked as toxic, in parts of a million
        private const double ToxicDeadly = 50;
        private const double ToxicDay = 2;

        // The lowest and highest part of the air, in a hundred, at which it burns. Measured at 20 degrees:
        // https://www.engineeringtoolbox.com/explosive-concentration-limits-d_423.html
        private static readonly Dictionary<Molecule, (double Lowest, double Highest)> BurningLimits = new()
        {
            { Molecules.Hydrogen, (4, 75) }, { Molecules.CarbonMonoxide, (12, 75) }, { Molecules.HydrogenSulfide, (4.3, 46) },
            { Molecules.Ammonia, (15, 28) }, { Molecules.Acetylene, (2.5, 100) }, { Molecules.Ethylene, (2.75, 28.6) },
            { Molecules.Benzene, (1.2, 7.8) }, { Molecules.Toluene, (1.1, 7.1) }, { Molecules.Ethanol, (3.3, 19) },
            { Molecules.Methanol, (6.7, 36) }, { Molecules.Isopropanol, (2, 12) }, { Molecules.Acetone, (2.6, 12.8) },
            { Molecules.Acetaldehyde, (4, 60) }, { Molecules.EthylAcetate, (2, 12) }, { Molecules.Hexane, (1.1, 7.5) },
            { Molecules.Chlorobenzene, (1.3, 9.6) }, { Molecules.Aniline, (1.3, 11) }, { Molecules.Phenol, (1.8, 8.6) },
            { Molecules.AceticAcid, (4, 19.9) }, { Molecules.Propylamine, (2, 10.4) }, { Molecules.Glycerol, (3, 19) }
        };

        // The rule of Jones: a gas burns at a little more than half of the part at which it would use all the oxygen of the air.
        // The highest limit is estimated as five times the lowest one
        private const double JonesPart = 0.55;
        private const double AirPerOxygen = 4.76;
        private const double HighestPart = 5;

        // The latent heat at the flash point, compared to the one at the boiling point. Chosen to fit measured flash points
        private const double FlashHeat = 1.15;

        // In liters for a mole at one atmosphere and one kelvin
        private const double GasVolume = ReactionEnergy.GasConstant * 1000 / 101.325;

        private const double Million = 1E6;

        /// <summary>
        /// How dangerous it is to breathe this air. From 1 on, one has to leave at once.
        /// </summary>
        /// <param name="air">
        /// The moles for a liter of the air. Not the gas of a Mixture itself: its liters say nothing about how thin it gets in the room
        /// </param>
        /// <param name="worst"> The one that is the most dangerous, null if there is none </param>
        public static double GetHarm(IReadOnlyDictionary<Molecule, float> air, double temperature, out Molecule worst)
        {
            return FindWorst(air, temperature, limits => limits.Deadly, out worst);
        }

        /// <summary>
        /// The same for a whole day of work, which is far less of the gas. 1 is the limit of NIOSH or OSHA.
        /// </summary>
        public static double GetDailyHarm(IReadOnlyDictionary<Molecule, float> air, double temperature, out Molecule worst)
        {
            return FindWorst(air, temperature, limits => limits.Day, out worst);
        }

        private static double FindWorst(IReadOnlyDictionary<Molecule, float> air, double temperature,
            Func<(double Deadly, double Day), double> getLimit, out Molecule worst)
        {
            worst = null;
            var most = 0.0;
            foreach (var (molecule, moles) in air)
            {
                if (moles <= 0 || !TryGetLimits(molecule, out var limits)) continue;
                var harm = GetPart(moles, temperature) * Million / getLimit(limits);
                if (harm <= most) continue;
                (most, worst) = (harm, molecule);
            }

            return most;
        }

        private static bool TryGetLimits(Molecule molecule, out (double Deadly, double Day) limits)
        {
            if (HarmLimits.TryGetValue(molecule, out limits)) return true;
            if (!molecule.HasTag(MoleculeTag.AcutelyToxic)) return false;

            limits = (ToxicDeadly, ToxicDay);
            return true;
        }

        /// <returns> From 0 to 1, how much of the air this gas is </returns>
        private static double GetPart(double moles, double temperature)
        {
            return moles * GasVolume * temperature;
        }

        /// <summary>
        /// How close the air is to catching fire: 1 is where it just burns. Several gases help each other, as Le Chatelier found.
        /// </summary>
        /// <param name="air"> See <see cref="GetHarm"/> </param>
        public static double GetBurnable(IReadOnlyDictionary<Molecule, float> air, double temperature)
        {
            return SumParts(air, temperature, limits => limits.Lowest);
        }

        /// <summary>
        /// Whether a flame or a spark sets the air on fire. With too much of the gas there is not enough oxygen for it.
        /// That is for a closed room or vessel: at an open vessel the edge of such a vapor burns, so there <see cref="GetBurnable"/> counts.
        /// </summary>
        /// <param name="air"> See <see cref="GetHarm"/> </param>
        public static bool CanBurn(IReadOnlyDictionary<Molecule, float> air, double temperature)
        {
            return GetBurnable(air, temperature) >= 1 && SumParts(air, temperature, limits => limits.Highest) <= 1;
        }

        private static double SumParts(IReadOnlyDictionary<Molecule, float> air, double temperature,
            Func<(double Lowest, double Highest), double> getLimit)
        {
            var sum = 0.0;
            foreach (var (molecule, moles) in air)
            {
                if (moles > 0 && FindBurningLimits(molecule) is { } limits) sum += GetPart(moles, temperature) * 100 / getLimit(limits);
            }

            return sum;
        }

        /// <summary>
        /// The temperature at which a liquid gives enough vapor to catch fire. It is estimated from the lowest part at which the
        /// vapor burns and the heat that boils the liquid, so it is some degrees off.
        /// </summary>
        /// <returns> In kelvins, or <see cref="float.MaxValue"/> if the liquid does not burn </returns>
        public static float GetFlashPoint(Molecule molecule)
        {
            var limits = FindBurningLimits(molecule);
            if (!limits.HasValue || molecule.GetBoilingPoint() >= float.MaxValue) return float.MaxValue;

            return molecule.GetBoilingPoint((float)(limits.Value.Lowest / 100), FlashHeat);
        }

        /// <summary> In a hundred of the air </summary>
        private static (double Lowest, double Highest)? FindBurningLimits(Molecule molecule)
        {
            if (BurningLimits.TryGetValue(molecule, out var known)) return known;
            var oxygen = GetNeededOxygen(molecule);
            if (oxygen <= 0) return null;

            var lowest = JonesPart * 100 / (1 + AirPerOxygen * oxygen);
            return (lowest, Math.Min(100, lowest * HighestPart));
        }

        /// <summary>
        /// The moles of oxygen that burn a mole of this, 0 if it does not burn. A molecule with as many halogens as hydrogens, as
        /// chloroform, does not burn either.
        /// </summary>
        private static double GetNeededOxygen(Molecule molecule)
        {
            if (molecule.IsIon() || molecule.IsSolid()) return 0;

            var atoms = molecule.GetMolecularFormula();
            double Count(Element element) => atoms.GetValueOrDefault(element);

            var hydrogen = Count(Element.Hydrogen);
            var halogens = Count(Element.Fluorine) + Count(Element.Chlorine) + Count(Element.Bromine) + Count(Element.Iodine);
            var (carbon, oxygen, sulfur) = (Count(Element.Carbon), Count(Element.Oxygen), Count(Element.Sulfur));
            if (hydrogen <= halogens) return 0;
            return Math.Max(0, carbon + sulfur + (hydrogen - halogens) / 4 - oxygen / 2);
        }
    }
}
