using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.api.molecule.group;
using com.ethnicthv.chemlab.engine.api.reaction;
using com.ethnicthv.chemlab.engine.formula;
using com.ethnicthv.chemlab.engine.molecule;
using com.ethnicthv.chemlab.engine.util;

namespace com.ethnicthv.chemlab.engine.reaction.generic
{
    /// <summary>
    /// A group takes the place of a hydrogen of a benzene ring: Ar-H + reagent => Ar-group + byproduct.
    /// The reactions of a molecule are created the first time it meets the reagent.
    /// </summary>
    public class AromaticSubstitution : IContentReaction, INeedReactantGroups
    {
        private const int MaxAtoms = 99;
        private const float LowestActivationEnergy = 10;

        private static readonly List<MoleculeGroup> ReactantGroups = new() { MoleculeGroup.Aromatic };

        // Mixtures are simulated in parallel, and all of them have to use the same new molecules
        private static readonly object Lock = new();
        private static readonly Dictionary<string, Molecule> Products = new();

        private readonly Dictionary<Molecule, List<ReactingReaction>> _reactions = new();

        public string Id { get; set; }
        public Molecule Reagent { get; set; }
        public Molecule Byproduct { get; set; }

        /// <summary> null if there is no need for one </summary>
        public Molecule Catalyst { get; set; }

        /// <summary> Next to or opposite of a group like the OH of phenol, a ring reacts without the catalyst </summary>
        public bool ReactivePositionsNeedNoCatalyst { get; set; }

        /// <summary> The new group, with a hydrogen first where it is bonded to the ring </summary>
        public string Group { get; set; }

        // For one position of benzene
        public float PreexponentialFactor { get; set; }
        public float ActivationEnergy { get; set; }
        public float EnthalpyChange { get; set; }

        public List<MoleculeGroup> GetReactantGroups()
        {
            return ReactantGroups;
        }

        public void CheckForReaction(ReactionContext context, in IOnlyPushList<IReactingReaction> result)
        {
            if (!context.ContainsMolecule(Reagent)) return;

            var hasCatalyst = Catalyst == null || context.ContainsMolecule(Catalyst);
            if (!hasCatalyst && !ReactivePositionsNeedNoCatalyst) return;

            foreach (var molecule in context.GetGroupMembers(MoleculeGroup.Aromatic))
            {
                foreach (var reaction in GetReactions(molecule)) result.Push(reaction);
            }
        }

        private List<ReactingReaction> GetReactions(Molecule molecule)
        {
            lock (Lock)
            {
                if (!_reactions.TryGetValue(molecule, out var reactions))
                {
                    reactions = CreateReactions(molecule);
                    _reactions.Add(molecule, reactions);
                }

                return reactions;
            }
        }

        private List<ReactingReaction> CreateReactions(Molecule molecule)
        {
            var reactions = new List<ReactingReaction>();
            var formula = (Formula)molecule.GetFormula();

            //Note: positions that give the same product are one reaction, as many times faster
            var products = AromaticPositions.Find(formula)
                .Select(position => (position, product: formula.ReplaceHydrogen(position.Hydrogen, Formula.Deserialize(Group))))
                .GroupBy(entry => entry.product.Serialize());
            foreach (var sameProduct in products)
            {
                var (position, product) = sameProduct.First();
                if (product.GetAtoms().Count > MaxAtoms) continue;

                var builder = ReactingReaction.GeneratedReactionBuilder(null).ID(Id)
                    .AddReactant(molecule).AddReactant(Reagent)
                    .AddProduct(GetProduct(sameProduct.Key, product)).AddProduct(Byproduct)
                    .PreexponentialFactor(PreexponentialFactor * sameProduct.Count())
                    .ActivationEnergy(System.Math.Max(LowestActivationEnergy, ActivationEnergy + position.EnergyChange))
                    .EnthalpyChange(EnthalpyChange);
                if (Catalyst != null && !(ReactivePositionsNeedNoCatalyst && position.IsVeryReactive))
                    builder.AddCatalyst(Catalyst, 1);
                reactions.Add(builder.Build());
            }

            return reactions;
        }

        private static Molecule GetProduct(string code, Formula formula)
        {
            if (Products.TryGetValue(code, out var product)) return product;

            //Note: read again to have atoms of its own, as it can react with the molecule that it was made from
            product = Molecule.Builder.Create(true).Structure(Formula.Deserialize(formula.Serialize())).Build();
            Products.Add(code, product);
            return product;
        }
    }
}
