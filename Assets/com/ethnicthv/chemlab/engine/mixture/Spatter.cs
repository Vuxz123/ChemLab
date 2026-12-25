using System;
using System.Collections.Generic;

namespace com.ethnicthv.chemlab.engine.mixture
{
    /// <summary>
    /// Finds out whether a liquid boils where it is poured into another one, so that drops fly out. Water on concentrated sulfuric
    /// acid does that, and water in hot oil. The other way around the acid sinks into a lot of water, which stays cool enough.
    /// </summary>
    public static class Spatter
    {
        // How many times its own volume a liquid mixes with at first. Estimated: a light one stays at the top, one that is this much
        // heavier, in grams for a liter, falls through the other
        private const float LightReach = 1;
        private const float HeavyReach = 10;
        private const double HeavyDifference = 250;

        /// <summary>
        /// Call it before the liquids are mixed, once for each part of a pour, as it mixes a copy. It changes neither of them.
        /// </summary>
        /// <param name="pouredVolume"> In liters, as the one of the target </param>
        /// <returns> The moles of liquid that become steam at once, 0 if nothing boils. Gas from a reaction is not counted </returns>
        public static float FindSteam(Mixture poured, float pouredVolume, Mixture target, float targetVolume)
        {
            if (poured == null || target == null || pouredVolume <= 0 || targetVolume <= 0) return 0;

            var reach = GetReach(poured, target);
            var (mixture, volume) = Mixture.Mix(new Dictionary<Mixture, float>
            {
                { poured.Copy(), pouredVolume },
                { target.Copy(), Math.Min(targetVolume, pouredVolume * reach) }
            });
            mixture.Pressure = target.Pressure;
            mixture.Tick(out _);

            var gas = mixture.ReleaseGas(ref volume, out var gasVolume);
            if (gas == null) return 0;

            var steam = 0f;
            foreach (var (molecule, moles) in gas.GetMixtureComposition())
            {
                if (!molecule.IsSolubleGas && !molecule.IsUnsolvableGas()) steam += moles * gasVolume;
            }

            return steam;
        }

        /// <returns> How many times its own volume of the target the poured liquid mixes with at once </returns>
        internal static float GetReach(Mixture poured, Mixture target)
        {
            var heavier = Math.Clamp((GetLiquidMass(poured) - GetLiquidMass(target)) / HeavyDifference, 0, 1);
            return (float)(LightReach + (HeavyReach - LightReach) * heavier);
        }

        // Of a liter, in grams
        private static double GetLiquidMass(Mixture mixture)
        {
            var mass = 0.0;
            foreach (var (molecule, moles) in mixture.GetMixtureComposition()) mass += moles * molecule.GetMass();
            return mass;
        }
    }
}
