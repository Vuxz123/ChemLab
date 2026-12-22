namespace com.ethnicthv.chemlab.engine.api.reaction
{
    /// <summary>
    /// A generated reaction that depends only on which Molecules there are, not on their amounts. It always gives the
    /// same reactions for the same Molecules and can be used by several threads, so its results can be kept.
    /// </summary>
    public interface IContentReaction : IReaction
    {
    }
}
