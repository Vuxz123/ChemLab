using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.api.reaction;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;

namespace com.ethnicthv.chemlab.engine.reaction.generic
{
    /// <summary>
    /// Hydrogen sulfide makes the solid sulfides of heavy metals, which have so small solubilities that even an acid does not
    /// stop most of them. How an acid dissolves the others is in <see cref="AcidGasReactions"/>.
    /// </summary>
    public sealed class SulfideReactions : IWaterReactionSource
    {
        // In moles for a liter of water
        private const double MaxSolubility = 1E-8;

        // Estimated, the solid is there as soon as they are mixed
        private const double Rate = 1E3;
        private const double Energy = 30;
        private const double Never = 1E15;

        public IEnumerable<WaterReaction> FindReactions(WaterReactionContext context)
        {
            if (!context.Fluids.Contains(Molecules.HydrogenSulfide)) yield break;
            foreach (var metal in context.Fluids.Where(ion => ion.GetCharge() > 0 && ion != Molecules.Proton))
            {
                var salt = SaltCatalog.Get(metal, Molecules.Sulfide);
                if (salt == null || salt.GetSolubility() > MaxSolubility) continue;
                yield return Create(salt, metal);
            }
        }

        private static WaterReaction Create(Molecule salt, Molecule metal)
        {
            var metals = salt.Ions.First(entry => entry.Ion != Molecules.Sulfide).Count;
            var sulfides = salt.Ions.First(entry => entry.Ion == Molecules.Sulfide).Count;
            var (first, second) = (FindPair(Molecules.HydrogenSulfide), FindPair(Molecules.Hydrogensulfide));
            //Note: an Equilibrium compares the gas to the one above the water
            var equilibrium = new Equilibrium(new[] { (metal, metals), (Molecules.HydrogenSulfide, sulfides) },
                new[] { (salt, 1), (Molecules.Proton, 2 * sulfides) },
                temperature => Math.Pow(first.GetConstant(temperature) * second.GetConstant(temperature) *
                    Math.Max(1E-6, Molecules.HydrogenSulfide.GetGasSolubility(temperature)), sulfides) / salt.GetSolubilityProduct(temperature),
                sulfides * (first.Enthalpy + second.Enthalpy + Molecules.HydrogenSulfide.GasDissolutionEnthalpy) - salt.DissolutionEnthalpy);
            //Note: the way back starts at the surface of the solid, so it is not done here
            return new WaterReaction(equilibrium, Rate, Energy, _ => 1, mixture => equilibrium.IsTooFar(mixture, 1) ? Never : 1);
        }

        private static AcidPair FindPair(Molecule acid)
        {
            return AcidPair.All.First(pair => pair.Acid == acid);
        }
    }
}
