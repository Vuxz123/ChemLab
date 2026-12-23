using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.molecule;
using com.ethnicthv.chemlab.engine.reaction;

namespace com.ethnicthv.chemlab.engine.mixture
{
    /// <summary>
    /// Finds how the electrons of a Mixture can go from one substance to another, as when iron takes the place of copper.
    /// </summary>
    internal static class RedoxReactions
    {
        // The speed is not known from the energy. These values look right: zinc takes some seconds in a strong acid
        private const double SlowestRate = 0.02;

        // There is nearly nothing left of the reactants, so it never goes back
        private const double CompleteConstant = 1E10;

        // Larger ones make no difference, but are too large to calculate with
        private const double LargestConstant = 1E200;

        public static IEnumerable<WaterReaction> FindAll(ICollection<Molecule> fluids, ICollection<Molecule> solids)
        {
            //Note: a Molecule that is not registered can be there as another object
            var novel = fluids.Concat(solids).Where(molecule => molecule.IsNovel())
                .GroupBy(molecule => molecule.GetFullID()).ToDictionary(same => same.Key, same => same.First());
            var couples = RedoxCouple.All.Where(couple => Has(couple.Oxidized) || Has(couple.Reduced)).ToList();

            return from taker in couples
                from giver in couples
                where taker.Potential > giver.Potential && CanReact(taker, giver)
                where CanGo(taker, giver) || CanGoBack(taker, giver)
                select Create(taker, giver, FindSame);

            Molecule FindSame(Molecule molecule)
            {
                return molecule.IsNovel() ? novel.GetValueOrDefault(molecule.GetFullID(), molecule) : molecule;
            }

            bool Has(Molecule molecule)
            {
                var same = FindSame(molecule);
                return fluids.Contains(same) || solids.Contains(same);
            }

            bool CanGo(RedoxCouple taker, RedoxCouple giver)
            {
                return Has(taker.Oxidized) && Has(giver.Reduced) && !giver.GivesGas;
            }

            bool CanGoBack(RedoxCouple taker, RedoxCouple giver)
            {
                if (!Has(taker.Reduced) || !Has(giver.Oxidized) || taker.GivesGas) return false;
                var (reactants, products) = taker.Join(giver);
                return GetConstant(ReactionEnergy.Find(reactants, products).Value, ReactionEnergy.StandardTemperature) < CompleteConstant;
            }
        }

        private static bool CanReact(RedoxCouple taker, RedoxCouple giver)
        {
            //Note: a gas leaves the water before it can give its electrons back
            if (taker.GivesGas && giver.GivesGas) return false;
            //Note: and hydrogen would be too slow without a catalyst. It is the same for a metal with plain water, unless
            //it is a very active one
            if (giver.Reduced == Molecules.Hydrogen) return false;
            //Note: the reaction of sodium is registered on its own
            if (giver.Reduced == Molecules.Sodium) return false;
            return giver.IsWaterMetal == (taker == RedoxCouple.Water);
        }

        private static WaterReaction Create(RedoxCouple taker, RedoxCouple giver, Func<Molecule, Molecule> findSame)
        {
            var (reactants, products) = taker.Join(giver);
            //Note: all the couples have a known energy
            var energy = ReactionEnergy.Find(reactants, products).Value;
            var equilibrium = new Equilibrium(Replace(reactants), Replace(products),
                temperature => GetConstant(energy, temperature), energy.Enthalpy);

            return new WaterReaction(equilibrium,
                SlowestRate * Math.Pow(10, taker.Potential - giver.Potential) * taker.Speed * giver.Speed,
                Math.Max(taker.ActivationEnergy, giver.ActivationEnergy),
                molecule => molecule == taker.Oxidized ? taker.Order : molecule == giver.Oxidized ? giver.Order : 1,
                //Note: a nitrate takes the hydrogen before it can leave the metal
                taker == RedoxCouple.Hydrogen ? Molecules.Nitrate : null);

            (Molecule, int)[] Replace(List<(Molecule Molecule, int Count)> side)
            {
                return side.Select(entry => (findSame(entry.Molecule), entry.Count)).ToArray();
            }
        }

        private static double GetConstant(ReactionEnergy energy, double temperature)
        {
            return Math.Min(energy.GetEquilibriumConstant(temperature), LargestConstant);
        }
    }
}
