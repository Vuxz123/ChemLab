using com.ethnicthv.chemlab.engine.reaction.generic;

namespace com.ethnicthv.chemlab.engine.reaction
{
    /// <summary>
    /// The reactions of the functional groups on a carbon chain. The ones of benzene rings are in <see cref="AromaticReactions"/>.
    /// </summary>
    public static class OrganicReactions
    {
        public static void Register()
        {
            ReactionProgram.Instance.RegisterReaction(new AcylReactions());
            ReactionProgram.Instance.RegisterReaction(new HalideReactions());
            ReactionProgram.Instance.RegisterReaction(new DiazoniumReactions());
            ReactionProgram.Instance.RegisterReaction(new HalogenAddition());
            ReactionProgram.Instance.RegisterReaction(new AlkeneReactions());
            ReactionProgram.Instance.RegisterReaction(new OrganicOxidation());
            ReactionProgram.Instance.RegisterReaction(new HaloformReactions());
        }
    }
}
