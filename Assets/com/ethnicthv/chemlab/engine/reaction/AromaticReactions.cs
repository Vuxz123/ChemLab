using com.ethnicthv.chemlab.engine.molecule;
using com.ethnicthv.chemlab.engine.reaction.generic;

namespace com.ethnicthv.chemlab.engine.reaction
{
    /// <summary>
    /// The reactions of every molecule with a benzene ring.
    /// </summary>
    public static class AromaticReactions
    {
        public static readonly AromaticSubstitution Nitration = new()
        {
            Id = "aromatic_nitration",
            Reagent = Molecules.NitricAcid,
            Byproduct = Molecules.Water,
            Catalyst = Molecules.SulfuricAcid,
            Group = "linear:HN^1(=O)O^-1",
            PreexponentialFactor = 8e5f,
            ActivationEnergy = 60,
            EnthalpyChange = -117
        };

        public static readonly AromaticSubstitution Sulfonation = new()
        {
            Id = "aromatic_sulfonation",
            Reagent = Molecules.Oleum,
            Byproduct = Molecules.SulfuricAcid,
            Group = "linear:HS(=O)(=O)OH",
            PreexponentialFactor = 1e5f,
            ActivationEnergy = 50,
            EnthalpyChange = -90
        };

        public static readonly AromaticSubstitution Bromination = new()
        {
            Id = "aromatic_bromination",
            Reagent = Molecules.Bromine,
            Byproduct = Molecules.HydrobromicAcid,
            Catalyst = Molecules.IronTribromide,
            ReactivePositionsNeedNoCatalyst = true,
            Group = "linear:HBr",
            PreexponentialFactor = 8e6f,
            ActivationEnergy = 55,
            EnthalpyChange = -45
        };

        public static void Register()
        {
            ReactionProgram.Instance.RegisterReaction(Nitration);
            ReactionProgram.Instance.RegisterReaction(Sulfonation);
            ReactionProgram.Instance.RegisterReaction(Bromination);
        }
    }
}
