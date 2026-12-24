using System.Collections.Generic;
using com.ethnicthv.chemlab.engine.api.reaction;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;

namespace com.ethnicthv.chemlab.engine.reaction.generic
{
    /// <summary>
    /// What iodine and iodide do besides giving their electrons away: iodide holds iodine in the water, and copper makes a white
    /// solid with iodide and leaves half of it as iodine.
    /// </summary>
    public sealed class IodineReactions : IWaterReactionSource
    {
        // Estimated, it is over as soon as they are mixed
        private const double CopperRate = 100;
        private const double CopperEnergy = 40;

        private static readonly WaterReaction Triiodide = new(EnergyEquilibrium.Create(
            new[] { (Molecules.Iodine, 1), (Molecules.Iodide, 1) }, new[] { (Molecules.Triiodide, 1) }));

        private static readonly WaterReaction Copper = new(EnergyEquilibrium.Create(
                new[] { (Molecules.Copper2Ion, 2), (Molecules.Iodide, 4) }, new[] { (Molecules.CopperIodide, 2), (Molecules.Iodine, 1) }),
            CopperRate, CopperEnergy);

        public IEnumerable<WaterReaction> FindReactions(WaterReactionContext context)
        {
            var fluids = context.Fluids;
            var hasIodide = fluids.Contains(Molecules.Iodide);
            var hasIodine = fluids.Contains(Molecules.Iodine);
            if (fluids.Contains(Molecules.Copper2Ion) && hasIodide || context.Solids.Contains(Molecules.CopperIodide) && hasIodine)
                yield return Copper;
            if (hasIodide && hasIodine || fluids.Contains(Molecules.Triiodide)) yield return Triiodide;
        }
    }
}
