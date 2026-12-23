using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.molecule;
using com.ethnicthv.chemlab.engine.reaction;

namespace com.ethnicthv.chemlab.engine.mixture
{
    /// <summary>
    /// Electrons that go from one substance to another in water, as when iron takes the place of copper. It never changes
    /// once created.
    /// </summary>
    internal sealed class RedoxReaction
    {
        // The speed is not known from the energy. These values look right: zinc takes some seconds in a strong acid
        private const double SlowestRate = 0.02;
        private const double ActivationEnergy = 40;

        // There is nearly nothing left of the reactants, so it never goes back
        private const double CompleteConstant = 1E10;

        // Larger ones make no difference, but are too large to calculate with
        private const double LargestConstant = 1E200;

        public readonly Equilibrium Equilibrium;

        /// <summary> In kJ for a mole of the reaction, negative if it gives heat </summary>
        public readonly double Enthalpy;

        private readonly double _rate;

        private RedoxReaction(RedoxCouple taker, RedoxCouple giver, Func<Molecule, Molecule> findSame)
        {
            var (reactants, products) = taker.Join(giver);
            //Note: all the couples have a known energy
            var energy = ReactionEnergy.Find(reactants, products).Value;
            Enthalpy = energy.Enthalpy;
            Equilibrium = new Equilibrium(Replace(reactants), Replace(products), GetConstant(energy));
            _rate = SlowestRate * Math.Pow(10, taker.Potential - giver.Potential);

            (Molecule, int)[] Replace(List<(Molecule Molecule, int Count)> side)
            {
                return side.Select(entry => (findSame(entry.Molecule), entry.Count)).ToArray();
            }
        }

        private static double GetConstant(ReactionEnergy energy)
        {
            return Math.Min(energy.GetEquilibriumConstant(ReactionEnergy.StandardTemperature), LargestConstant);
        }

        public static List<RedoxReaction> FindAll(ICollection<Molecule> fluids, ICollection<Molecule> solids)
        {
            //Note: a Molecule that is not registered can be there as another object
            var novel = fluids.Concat(solids).Where(molecule => molecule.IsNovel())
                .GroupBy(molecule => molecule.GetFullID()).ToDictionary(same => same.Key, same => same.First());
            var couples = RedoxCouple.All.Where(couple => Has(couple.Oxidized) || Has(couple.Reduced)).ToList();

            return (from taker in couples
                from giver in couples
                where taker.Potential > giver.Potential && CanReact(taker, giver)
                where Has(taker.Oxidized) && Has(giver.Reduced) || CanGoBack(taker, giver)
                select new RedoxReaction(taker, giver, FindSame)).ToList();

            Molecule FindSame(Molecule molecule)
            {
                return molecule.IsNovel() ? novel.GetValueOrDefault(molecule.GetFullID(), molecule) : molecule;
            }

            bool Has(Molecule molecule)
            {
                var same = FindSame(molecule);
                return fluids.Contains(same) || solids.Contains(same);
            }

            bool CanGoBack(RedoxCouple taker, RedoxCouple giver)
            {
                if (!Has(taker.Reduced) || !Has(giver.Oxidized)) return false;
                var (reactants, products) = taker.Join(giver);
                return GetConstant(ReactionEnergy.Find(reactants, products).Value) < CompleteConstant;
            }
        }

        private static bool CanReact(RedoxCouple taker, RedoxCouple giver)
        {
            //Note: hydrogen leaves the water, and would be too slow without a catalyst
            if (giver.Reduced == Molecules.Hydrogen) return false;
            //Note: the reaction of sodium is registered on its own
            if (giver.Reduced == Molecules.Sodium) return false;
            return giver.IsWaterMetal == (taker == RedoxCouple.Water);
        }

        /// <summary>
        /// How many moles of the reaction a liter of the Mixture does in a second.
        /// </summary>
        public double GetSpeed(Mixture mixture, bool goesBack)
        {
            const double standardTemperature = ReactionEnergy.StandardTemperature;
            var speed = _rate * Math.Exp(ActivationEnergy / ReactionEnergy.GasConstant *
                                         (1 / standardTemperature - 1 / mixture.GetTemperature()));
            foreach (var (molecule, _) in goesBack ? Equilibrium.Products : Equilibrium.Reactants)
            {
                if (molecule == Molecules.Water || Equilibrium.IsGas(molecule, mixture)) continue;

                //Note: only the surface of a solid reacts
                var moles = mixture.GetMoles(molecule);
                speed *= molecule.IsSolid() ? Math.Pow(moles, 2 / 3.0) : moles;
            }

            return speed;
        }
    }
}
