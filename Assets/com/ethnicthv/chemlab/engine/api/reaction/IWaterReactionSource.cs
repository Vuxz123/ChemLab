using System.Collections.Generic;
using com.ethnicthv.chemlab.engine.mixture;

namespace com.ethnicthv.chemlab.engine.api.reaction
{
    /// <summary>
    /// Generates the reactions of one kind that can go both ways in water, as the ones of metals with acids. Register it in
    /// the <see cref="com.ethnicthv.chemlab.engine.reaction.ReactionProgram"/>. As with an <see cref="IContentReaction"/>,
    /// they depend only on which Molecules there are, and several threads can ask for them.
    /// </summary>
    public interface IWaterReactionSource
    {
        IEnumerable<WaterReaction> FindReactions(WaterReactionContext context);
    }
}
