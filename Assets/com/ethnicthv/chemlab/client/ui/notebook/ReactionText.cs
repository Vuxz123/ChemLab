using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.api.reaction;
using com.ethnicthv.chemlab.engine.molecule;

namespace com.ethnicthv.chemlab.client.ui.notebook
{
    /// <summary>
    /// What the notebook writes about a reaction.
    /// </summary>
    public static class ReactionText
    {
        private const string Unknown = "?";

        /// <summary>
        /// "acid.water_split" becomes "Acid Water Split".
        /// </summary>
        public static string WriteName(IReactingReaction reaction)
        {
            var words = reaction.GetId().Split(new[] { '_', '.', ' ' }, StringSplitOptions.RemoveEmptyEntries);
            return string.Join(" ", words.Select(word => char.ToUpperInvariant(word[0]) + word[1..]));
        }

        /// <summary> For a text that knows rich tags </summary>
        public static string WriteEquation(IReactingReaction reaction)
        {
            return WriteEquation(reaction.GetReactants().Select(molecule => (molecule, reaction.GetReactantMolarRatio(molecule))),
                reaction.GetProducts().Select(molecule => (molecule, reaction.GetProductMolarRatio(molecule))));
        }

        /// <summary> For a text that knows rich tags. What is not known yet is a question mark </summary>
        public static string WriteEquation(IEnumerable<(Molecule Molecule, int Ratio)> reactants,
            IEnumerable<(Molecule Molecule, int Ratio)> products, bool isReversible = false)
        {
            return $"{WriteSide(reactants)} {(isReversible ? "⇌" : "→")} {WriteSide(products)}";
        }

        /// <summary> They change the speed, but are not used up </summary>
        public static List<Molecule> GetCatalysts(IReactingReaction reaction)
        {
            var (reactants, products) = (reaction.GetReactants(), reaction.GetProducts());
            return reaction.GetOrders().Keys.Where(molecule => !reactants.Contains(molecule) && !products.Contains(molecule)).ToList();
        }

        private static string WriteSide(IEnumerable<(Molecule Molecule, int Ratio)> parts)
        {
            return string.Join(" + ", parts.Select(part =>
                (part.Ratio == 1 ? "" : part.Ratio + " ") + (part.Molecule == null ? Unknown : CompoundDetails.WriteFormula(part.Molecule)))
                .DefaultIfEmpty(Unknown));
        }
    }
}
