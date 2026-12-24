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
    /// Finds the metals that take the place of another one in a solid salt, as zinc in silver chloride. There are so few
    /// ions in the water that it would take hours to go through them.
    /// </summary>
    public sealed class SaltRedoxReactions : IWaterReactionSource
    {
        // In moles for a liter of water. Salts that dissolve better give enough ions
        private const double MaxSolubility = 0.01;

        // Of two solids that touch each other, in moles for a cm² and a second. Estimated
        private const double Rate = 1E-7;
        private const double ActivationEnergy = 40;

        public IEnumerable<WaterReaction> FindReactions(WaterReactionContext context)
        {
            var solids = context.Solids;
            //Note: a Molecule that is not registered can be there as another object
            var novel = context.Fluids.Concat(solids).Where(molecule => molecule.IsNovel())
                .GroupBy(molecule => molecule.GetFullID()).ToDictionary(same => same.Key, same => same.First());

            foreach (var salt in context.Dissolutions)
            {
                var solid = salt.Reactants[0].Molecule;
                if (!solids.Contains(solid) || SaltEquilibria.NeedsWater(salt) || solid.GetSolubility() >= MaxSolubility) continue;

                foreach (var taker in RedoxCouple.All.Where(couple => couple.Reduced.IsSolid()))
                {
                    var ion = FindSame(taker.Oxidized);
                    var count = salt.Products.FirstOrDefault(part => part.Molecule == ion).Count;
                    if (count == 0) continue;

                    foreach (var giver in RedoxCouple.All)
                    {
                        if (!giver.Reduced.IsSolid() || !solids.Contains(FindSame(giver.Reduced))) continue;
                        if (taker.Potential <= giver.Potential || !RedoxReactions.CanReact(taker, giver)) continue;
                        yield return Create(salt, ion, count, taker, giver, FindSame);
                    }
                }
            }

            Molecule FindSame(Molecule molecule)
            {
                return molecule.IsNovel() ? novel.GetValueOrDefault(molecule.GetFullID(), molecule) : molecule;
            }
        }

        //Note: the salt dissolves as many times as it takes to give all the ions of the metals' reaction
        private static WaterReaction Create(Equilibrium salt, Molecule ion, int count, RedoxCouple taker, RedoxCouple giver,
            Func<Molecule, Molecule> findSame)
        {
            var (reactants, products) = taker.Join(giver);
            //Note: all the couples have a known energy
            var energy = ReactionEnergy.Find(reactants, products).Value;
            var ions = reactants.First(entry => entry.Molecule == taker.Oxidized).Count;
            var solid = salt.Reactants[0].Molecule;

            return new WaterReaction(new Equilibrium(
                    reactants.Where(entry => entry.Molecule != taker.Oxidized)
                        .Select(entry => (findSame(entry.Molecule), entry.Count * count)).Append((solid, ions)).ToArray(),
                    products.Select(entry => (findSame(entry.Molecule), entry.Count * count))
                        .Concat(salt.Products.Where(part => part.Molecule != ion)
                            .Select(part => (part.Molecule, part.Count * ions))).ToArray(),
                    temperature => Math.Pow(RedoxReactions.GetConstant(energy, temperature), count) *
                                   Math.Pow(solid.GetSolubilityProduct(temperature), ions),
                    count * energy.Enthalpy + ions * salt.Enthalpy),
                Rate, ActivationEnergy, isOnSurface: true);
        }
    }
}
