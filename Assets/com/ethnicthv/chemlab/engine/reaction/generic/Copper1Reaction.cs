using System.Collections.Generic;
using com.ethnicthv.chemlab.engine.api.reaction;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;

namespace com.ethnicthv.chemlab.engine.reaction.generic
{
    /// <summary>
    /// The copper(I) ion does not last in water: one takes the electron of another, as when an acid dissolves the red oxide.
    /// </summary>
    public sealed class Copper1Reaction : IWaterReactionSource
    {
        // Estimated, it is over at once
        private const double Rate = 1E4;
        private const double Energy = 40;

        private static readonly WaterReaction Reaction = new(EnergyEquilibrium.Create(
            new[] { (Molecules.Copper1Ion, 2) }, new[] { (Molecules.Copper2Ion, 1), (Molecules.Copper, 1) }), Rate, Energy);

        public IEnumerable<WaterReaction> FindReactions(WaterReactionContext context)
        {
            //Note: iodide holds the ion in its solid
            if (context.Fluids.Contains(Molecules.Copper1Ion) && !context.Solids.Contains(Molecules.CopperIodide)) yield return Reaction;
        }
    }
}
