namespace com.ethnicthv.chemlab.client.game.reaction
{
    /// <summary>
    /// Something in which reactions can happen.
    /// </summary>
    public interface IReactionSource
    {
        ReactionLog Reactions { get; }
    }
}
