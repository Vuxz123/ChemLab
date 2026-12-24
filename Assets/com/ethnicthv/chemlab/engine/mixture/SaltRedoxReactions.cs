using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.molecule;
using com.ethnicthv.chemlab.engine.reaction;

namespace com.ethnicthv.chemlab.engine.mixture
{
    /// <summary>
    /// Finds the metals that take the place of another one in a solid salt, as zinc in silver chloride. There are so few
    /// ions in the water that it would take hours to go through them.
    /// </summary>
    internal static class SaltRedoxReactions
    {
        // In moles for a liter of water. Salts that dissolve better give enough ions
        private const double MaxSolubility = 0.01;

        // Of two solids that touch each other, in moles for a liter and a second
        private const double Rate = 0.1;
        private const double ActivationEnergy = 40;

        public static IEnumerable<WaterReaction> FindAll(List<Equilibrium> dissolutions, ICollection<Molecule> solids,
            Func<RedoxCouple, RedoxCouple, bool> canReact, Func<Molecule, Molecule> findSame)
        {
            foreach (var salt in dissolutions)
            {
                var solid = salt.Reactants[0].Molecule;
                if (!solids.Contains(solid) || SaltEquilibria.NeedsWater(salt) || solid.GetSolubility() >= MaxSolubility) continue;

                foreach (var taker in RedoxCouple.All.Where(couple => couple.Reduced.IsSolid()))
                {
                    var ion = findSame(taker.Oxidized);
                    var count = salt.Products.FirstOrDefault(part => part.Molecule == ion).Count;
                    if (count == 0) continue;

                    foreach (var giver in RedoxCouple.All)
                    {
                        if (!giver.Reduced.IsSolid() || !solids.Contains(findSame(giver.Reduced))) continue;
                        if (taker.Potential <= giver.Potential || !canReact(taker, giver)) continue;
                        yield return Create(salt, ion, count, taker, giver, findSame);
                    }
                }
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
                Rate, ActivationEnergy);
        }
    }
}
