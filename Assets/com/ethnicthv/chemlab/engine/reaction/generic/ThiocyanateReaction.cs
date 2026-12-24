using System.Collections.Generic;
using com.ethnicthv.chemlab.engine.api.reaction;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;

namespace com.ethnicthv.chemlab.engine.reaction.generic
{
    /// <summary>
    /// Thiocyanate makes iron(III) as red as blood, which shows very little of it.
    /// </summary>
    public sealed class ThiocyanateReaction : IWaterReactionSource
    {
        // From appendix K of OpenStax Chemistry 2e: https://openstax.org/books/chemistry-2e/pages/k-formation-constants-for-complex-ions.
        // The heat is small, and it is not counted
        private const double Constant = 890;

        private static readonly WaterReaction Reaction = new(new Equilibrium(
            new[] { (Molecules.Iron3Ion, 1), (Molecules.Thiocyanate, 1) }, new[] { (Molecules.IronThiocyanateIon, 1) }, _ => Constant, 0));

        public IEnumerable<WaterReaction> FindReactions(WaterReactionContext context)
        {
            var fluids = context.Fluids;
            if (fluids.Contains(Molecules.IronThiocyanateIon) || fluids.Contains(Molecules.Iron3Ion) && fluids.Contains(Molecules.Thiocyanate))
                yield return Reaction;
        }
    }
}
