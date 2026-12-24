using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.molecule;
using com.ethnicthv.chemlab.engine.reaction;

namespace com.ethnicthv.chemlab.engine.solid
{
    /// <summary>
    /// Finds how charcoal, hydrogen and carbon monoxide make metals of hot oxides. The published energies decide which oxides, and from
    /// which temperature on.
    /// </summary>
    internal static class OxideReductions
    {
        // In kelvins. Estimated: the powders only touch each other at a few places, so they need a strong flame
        private const double Charcoal = 870;

        // In kelvins. Copper oxide powder that gets hotter starts to react at about 280 degrees in hydrogen, and at 200 in carbon
        // monoxide: https://you.stonybrook.edu/frenkel/files/2016/10/cuo-jacs-ue9oxw.pdf and
        // https://you.stonybrook.edu/frenkel/files/2016/10/cuo-jpc-v5g2if.pdf. Taken for all oxides
        private const double Hydrogen = 553;
        private const double CarbonMonoxide = 473;

        // Estimated: a mixture glows for a minute or two
        private static readonly SlowStart CharcoalStart = new(0.02, 1000, 150);

        /// <returns> For a mole of carbon, null if it would need more heat than any flame has </returns>
        public static HeatReaction FindWithCharcoal(Molecule oxide)
        {
            // Carbon dioxide or monoxide, the one that comes at the lower temperature. That is the first for copper and iron, and the
            // second for zinc
            return new[] { (Gas: Molecules.CarbonDioxide, Oxygen: 2), (Gas: Molecules.CarbonMonoxide, Oxygen: 1) }
                .Select(entry => Create(oxide, entry.Gas, entry.Oxygen))
                .Where(entry => entry.Reaction != null).OrderBy(entry => entry.Start).FirstOrDefault().Reaction;
        }

        private static (HeatReaction Reaction, double Start) Create(Molecule oxide, Molecule gas, int oxygen)
        {
            if (!TryGetOxide(oxide, out var metals, out var count, out var energy)) return default;
            var made = gas.GetFormationEnergy().Value;
            var used = (double)oxygen / count;
            var (enthalpy, gibbs) = (made.Enthalpy - used * energy.Enthalpy, made.Gibbs - used * energy.Gibbs);
            var start = FindStart(enthalpy, gibbs);
            if (start > HottestFlame) return default;
            var products = metals.Select(entry => (entry.Metal, entry.Count * used)).Append((gas, 1.0)).ToArray();
            return (new HeatReaction(Molecules.Charcoal, products, enthalpy, gibbs, Math.Max(Charcoal, start), null, oxide, used,
                start: CharcoalStart), start);
        }

        // In kelvins, the same as in SolidSample
        internal const double HottestFlame = 2000;

        // Where the energy gets negative, 0 if it always is
        private static double FindStart(double enthalpy, double gibbs)
        {
            var entropy = (enthalpy - gibbs) / ReactionEnergy.StandardTemperature;
            if (enthalpy <= 0) return 0;
            return entropy <= 0 ? double.MaxValue : enthalpy / entropy;
        }

        /// <returns> For a mole of the oxide, null if the gas does nothing with it </returns>
        public static HeatReaction FindWithGas(Molecule oxide, Molecule gas)
        {
            FormationEnergy made;
            Molecule product;
            if (gas == Molecules.Hydrogen) (made, product) = (HeatReactions.Steam, Molecules.Water);
            else if (gas == Molecules.CarbonMonoxide) (made, product) = (Molecules.CarbonDioxide.GetFormationEnergy().Value, Molecules.CarbonDioxide);
            else return null;
            if (!TryGetOxide(oxide, out var metals, out var count, out var energy)) return null;

            var taken = gas.GetFormationEnergy().Value;
            return new HeatReaction(oxide, metals.Append((product, count)).ToArray(),
                count * (made.Enthalpy - taken.Enthalpy) - energy.Enthalpy, count * (made.Gibbs - taken.Gibbs) - energy.Gibbs,
                gas == Molecules.Hydrogen ? Hydrogen : CarbonMonoxide, null, gas, count);
        }

        private static bool TryGetOxide(Molecule oxide, out List<(Molecule Metal, double Count)> metals, out double oxygen,
            out (double Enthalpy, double Gibbs) energy)
        {
            metals = null;
            energy = default;
            oxygen = oxide.IsSalt ? oxide.Ions.FirstOrDefault(entry => entry.Ion == Molecules.Oxide).Count : 0;
            if (oxygen == 0) return false;
            var others = oxide.Ions.Where(entry => entry.Ion != Molecules.Oxide).ToList();
            //Note: manganese dioxide only gives a part of its oxygen, and the lower oxide is not known here
            if (others.Any(entry => entry.Ion.GetAtoms().Count != 1 || entry.Ion == Molecules.Manganese4Ion)) return false;
            if (FormationEnergies.Find(oxide.GetFormula().Serialize()) is not { Enthalpy: { } enthalpy, Gibbs: { } gibbs }) return false;

            energy = (enthalpy, gibbs);
            metals = others.GroupBy(entry => entry.Ion.GetAtoms()[0].GetElement())
                .Select(same => (HeatReactions.GetMetal(same.Key), (double)same.Sum(entry => entry.Count))).ToList();
            return true;
        }
    }
}
