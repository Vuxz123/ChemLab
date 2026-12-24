using System.Collections.Generic;
using com.ethnicthv.chemlab.engine.api.reaction;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;

namespace com.ethnicthv.chemlab.engine.reaction.generic
{
    /// <summary>
    /// Orange dichromate becomes yellow chromate in a base, and an acid makes it orange again.
    /// </summary>
    public sealed class ChromateReaction : IWaterReactionSource
    {
        //Note: an acid takes the hydroxide away, so this is enough for both ways
        private static readonly WaterReaction Reaction = new(EnergyEquilibrium.Create(
            new[] { (Molecules.Dichromate, 1), (Molecules.Hydroxide, 2) }, new[] { (Molecules.Chromate, 2), (Molecules.Water, 1) }));

        public IEnumerable<WaterReaction> FindReactions(WaterReactionContext context)
        {
            if (context.Fluids.Contains(Molecules.Dichromate) || context.Fluids.Contains(Molecules.Chromate)) yield return Reaction;
        }
    }
}
