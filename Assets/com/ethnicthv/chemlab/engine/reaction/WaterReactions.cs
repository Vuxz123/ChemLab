using com.ethnicthv.chemlab.engine.reaction.generic;

namespace com.ethnicthv.chemlab.engine.reaction
{
    /// <summary>
    /// The generated reactions that can go both ways in water.
    /// </summary>
    public static class WaterReactions
    {
        public static void Register()
        {
            var program = ReactionProgram.Instance;
            program.RegisterReaction(new RedoxReactions());
            program.RegisterReaction(new SaltRedoxReactions());
            program.RegisterReaction(new AcidGasReactions());
            program.RegisterReaction(new ChlorineReaction());
            program.RegisterReaction(new BleachReactions());
            program.RegisterReaction(new NitrogenOxideReactions());
            program.RegisterReaction(new AmmoniaReactions());
            program.RegisterReaction(new AmphotericReactions());
            program.RegisterReaction(new IodineReactions());
            program.RegisterReaction(new HalogensInBase());
            program.RegisterReaction(new ChromateReaction());
            program.RegisterReaction(new PeroxideReactions());
            program.RegisterReaction(new ManganeseReactions());
            program.RegisterReaction(new SulfideReactions());
            program.RegisterReaction(new ComplexReactions());
            program.RegisterReaction(new ComplexRedoxReactions());
            program.RegisterReaction(new Copper1Reaction());
            program.RegisterReaction(new SulfurReactions());
            program.RegisterReaction(new ColloidReactions());
        }
    }
}
