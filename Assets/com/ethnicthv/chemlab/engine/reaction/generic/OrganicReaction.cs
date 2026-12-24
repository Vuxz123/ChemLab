using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.api;
using com.ethnicthv.chemlab.engine.api.atom;
using com.ethnicthv.chemlab.engine.api.molecule.group;
using com.ethnicthv.chemlab.engine.api.reaction;
using com.ethnicthv.chemlab.engine.formula;
using com.ethnicthv.chemlab.engine.molecule;
using com.ethnicthv.chemlab.engine.util;

namespace com.ethnicthv.chemlab.engine.reaction.generic
{
    /// <summary>
    /// A kind of reaction of a functional group. What a molecule does with a reagent is found the first time they meet.
    /// </summary>
    public abstract class OrganicReaction : IContentReaction
    {
        // Molecules cannot have more
        private const int MaxAtoms = 99;

        // In kJ/(mol.K), and in kelvins
        private const double GasConstant = ReactionEnergy.GasConstant;
        private const double Temperature = ReactionEnergy.StandardTemperature;

        /// <summary> In moles for a liter. The rates that are measured in much water are divided by it </summary>
        protected const double PureWater = 55.3;

        // Mixtures are simulated in parallel, and all of them can use the same reactions
        private readonly object _lock = new();
        private readonly Dictionary<(Molecule, Molecule), List<ReactingReaction>> _reactions = new();

        public void CheckForReaction(ReactionContext context, in IOnlyPushList<IReactingReaction> result)
        {
            foreach (var (molecule, reagent) in FindPairs(context))
            {
                foreach (var reaction in GetReactions(molecule, reagent)) result.Push(reaction);
            }
        }

        /// <summary>
        /// The molecules that can react with each other.
        /// </summary>
        protected abstract IEnumerable<(Molecule Molecule, Molecule Reagent)> FindPairs(ReactionContext context);

        protected abstract IEnumerable<ReactingReaction> Create(Molecule molecule, Molecule reagent);

        protected static IEnumerable<Molecule> GetMembers(ReactionContext context, MoleculeGroup group)
        {
            return context.ContainsGroup(group) ? context.GetGroupMembers(group) : Enumerable.Empty<Molecule>();
        }

        private List<ReactingReaction> GetReactions(Molecule molecule, Molecule reagent)
        {
            lock (_lock)
            {
                if (!_reactions.TryGetValue((molecule, reagent), out var reactions))
                    _reactions.Add((molecule, reagent), reactions = Create(molecule, reagent).ToList());
                return reactions;
            }
        }

        /// <summary>
        /// What two molecules become.
        /// </summary>
        /// <returns> null if one of the products is too large </returns>
        protected static List<Molecule> Rearrange(Molecule molecule, Molecule reagent, IEnumerable<(Atom, Atom)> broken,
            IEnumerable<(Atom, Atom, Bond.BondType)> made)
        {
            var parts = Formula.Rearrange(new[] { (Formula)molecule.GetFormula(), (Formula)reagent.GetFormula() }, broken, made);
            if (parts.Any(part => part.GetAtoms().Count > MaxAtoms)) return null;
            return parts.Select(part => Molecule.Builder.Create(true).Structure(part).Build()).ToList();
        }

        /// <param name="catalyst"> null if there is none </param>
        /// <param name="rate"> At 25 degrees with a mole of everything in a liter, for a second </param>
        /// <param name="activationEnergy"> In kJ for a mole </param>
        /// <param name="enthalpy"> In kJ for a mole </param>
        protected static ReactingReaction Build(string id, IEnumerable<Molecule> reactants, IEnumerable<Molecule> products,
            Molecule catalyst, double rate, double activationEnergy, double enthalpy)
        {
            var builder = Start(id, rate, activationEnergy, enthalpy);
            foreach (var reactant in reactants) builder.AddReactant(reactant);
            foreach (var product in products.GroupBy(product => product)) builder.AddProduct(product.Key, product.Count());
            if (catalyst != null) builder.AddCatalyst(catalyst, 1);
            return builder.Build();
        }

        /// <summary> A reaction that still needs its reactants and products </summary>
        protected static ReactingReaction.ReactionBuilder Start(string id, double rate, double activationEnergy, double enthalpy)
        {
            return ReactingReaction.GeneratedReactionBuilder(null).ID(id)
                .PreexponentialFactor((float)(rate * Math.Exp(activationEnergy / (GasConstant * Temperature))))
                .ActivationEnergy((float)activationEnergy).EnthalpyChange((float)enthalpy);
        }

        protected static IEnumerable<Atom> GetNeighbors(Molecule molecule, Atom atom)
        {
            return ((Formula)molecule.GetFormula()).GetAtomBonds(atom).Select(bond => bond.GetDestinationAtom());
        }
    }
}
