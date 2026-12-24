using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.api.reaction;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;
using com.ethnicthv.chemlab.engine.reaction;

namespace com.ethnicthv.chemlab.engine.reaction.generic
{
    /// <summary>
    /// Finds how the electrons of a Mixture can go from one substance to another, as when iron takes the place of copper.
    /// </summary>
    public sealed class RedoxReactions : IWaterReactionSource
    {
        // Chosen, for the ones without a metal. The others are in MetalSpeed
        private const double SlowestRate = 0.02;

        // There is nearly nothing left of the reactants, so it never goes back
        private const double CompleteConstant = 1E10;

        // How much slower a metal gives hydrogen, for a mole of something in a liter that takes it away
        private const double HydrogenInhibition = 50;

        // The layer of oxide that a concentrated acid makes on some metals. It is there with about this many moles of the
        // acid that kept its proton in a liter, and a hot acid dissolves it
        private const double PassiveConcentration = 5;
        private const double PassiveOrder = 6;
        private const double PassiveSlowing = 1E4;
        private const double PassiveEnergy = 200;

        // Larger ones make no difference, but are too large to calculate with
        private const double LargestConstant = 1E200;

        public IEnumerable<WaterReaction> FindReactions(WaterReactionContext context)
        {
            var (fluids, solids) = (context.Fluids, context.Solids);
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

        internal static bool CanReact(RedoxCouple taker, RedoxCouple giver)
        {
            //Note: a gas leaves the water before it can give its electrons back
            if (taker.GivesGas && giver.GivesGas) return false;
            //Note: and hydrogen would be too slow without a catalyst. It is the same for a metal with plain water, unless
            //it is a very active one
            if (giver.Reduced == Molecules.Hydrogen) return false;
            //Note: this one is the reaction of chlorine with water, see ChlorineReaction
            if (taker.Reduced == giver.Reduced) return false;
            //Note: the reaction of sodium is registered on its own
            if (giver.Reduced == Molecules.Sodium) return false;
            //Note: lye dissolves the oxide of these, so that the water can take their electrons
            if (giver.NeedsBase) return taker == RedoxCouple.Water;
            if (taker.NeedsBase) return false;
            return giver.IsWaterMetal == (taker == RedoxCouple.Water);
        }

        private static WaterReaction Create(RedoxCouple taker, RedoxCouple giver, Func<Molecule, Molecule> findSame)
        {
            var (reactants, products) = taker.Join(giver);
            //Note: all the couples have a known energy
            var energy = ReactionEnergy.Find(reactants, products).Value;
            var equilibrium = new Equilibrium(Replace(reactants), Replace(products),
                temperature => GetConstant(energy, temperature), energy.Enthalpy);

            if (giver.Reduced.IsSolid())
            {
                var speed = MetalSpeed.Find(taker, giver);
                //Note: ions are counted themselves, as they decide how fast it is
                var counted = taker == RedoxCouple.Hydrogen || taker == RedoxCouple.Water ? giver.Reduced : taker.Oxidized;
                var slowing = GetSlowing(taker, giver);
                var hasToGetThere = counted == taker.Oxidized && !taker.GivesGas;
                var metal = findSame(giver.Reduced);
                return new WaterReaction(equilibrium, speed.Rate / reactants.First(entry => entry.Molecule == counted).Count,
                    speed.ActivationEnergy, molecule => molecule == taker.Oxidized ? speed.Order : 1,
                    hasToGetThere ? mixture => (slowing?.Invoke(mixture) ?? 1) / mixture.GetReach(metal) : slowing, true);
            }

            return new WaterReaction(equilibrium,
                SlowestRate * Math.Pow(10, taker.Potential - giver.Potential) * taker.Speed * giver.Speed,
                Math.Max(taker.ActivationEnergy, giver.ActivationEnergy),
                molecule => molecule == taker.Oxidized ? taker.Order : molecule == giver.Oxidized ? giver.Order : 1,
                GetSlowing(taker, giver));

            (Molecule, int)[] Replace(List<(Molecule Molecule, int Count)> side)
            {
                return side.Select(entry => (findSame(entry.Molecule), entry.Count)).ToArray();
            }
        }

        private static Func<Mixture, double> GetSlowing(RedoxCouple taker, RedoxCouple giver)
        {
            var givesHydrogen = taker == RedoxCouple.Hydrogen;
            if (giver.IsPassiveMetal)
                return mixture => (givesHydrogen ? GetHydrogenSlowing(mixture) : 1) * GetPassiveSlowing(mixture);
            return givesHydrogen ? GetHydrogenSlowing : null;
        }

        //Note: a nitrate or sulfuric acid takes the hydrogen before it can leave the metal
        private static double GetHydrogenSlowing(Mixture mixture)
        {
            return 1 + HydrogenInhibition * (mixture.GetMoles(Molecules.Nitrate) + mixture.GetMoles(Molecules.NitricAcid) +
                                             mixture.GetMoles(Molecules.SulfuricAcid));
        }

        private static double GetPassiveSlowing(Mixture mixture)
        {
            var acid = mixture.GetMoles(Molecules.NitricAcid) + mixture.GetMoles(Molecules.SulfuricAcid);
            if (acid <= 0) return 1;
            return 1 + PassiveSlowing * Math.Pow(acid / PassiveConcentration, PassiveOrder) *
                Math.Exp(PassiveEnergy / ReactionEnergy.GasConstant *
                         (1 / mixture.GetTemperature() - 1 / ReactionEnergy.StandardTemperature));
        }

        public static double GetConstant(ReactionEnergy energy, double temperature)
        {
            return Math.Min(energy.GetEquilibriumConstant(temperature), LargestConstant);
        }
    }
}
