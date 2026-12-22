using System.Collections.Generic;
using com.ethnicthv.chemlab.engine.molecule;
using com.ethnicthv.chemlab.engine.reaction;

namespace com.ethnicthv.chemlab.client.ui.menu.newreaction
{
    /// <summary>
    /// The values typed in the new reaction form. Checks them and prepares the reaction they describe.
    /// </summary>
    public class ReactionForm
    {
        public string Id;
        public IReadOnlyList<(string id, int ratio, int order)> Reactants;
        public IReadOnlyList<(string id, int ratio)> Products;
        public IReadOnlyList<(string id, int order)> Catalysts;
        public string PreexponentialFactor;
        public string ActivationEnergy;
        public string EnthalpyChange;
        public string StandardHalfCellPotential;
        public bool IsReversible;

        /// <summary>
        /// Nothing is registered until the builder is built.
        /// </summary>
        public bool TryCreateBuilder(out ReactingReaction.ReactionBuilder builder, out string error)
        {
            builder = null;
            error = GetError();
            if (error != null) return false;

            builder = ReactingReaction.CreateBuilder().ID(Id);

            foreach (var (id, ratio, order) in Reactants)
            {
                builder.AddReactant(Molecule.GetMolecule(id), ratio, order);
            }

            foreach (var (id, ratio) in Products)
            {
                builder.AddProduct(Molecule.GetMolecule(id), ratio);
            }

            foreach (var (id, order) in Catalysts)
            {
                builder.AddCatalyst(Molecule.GetMolecule(id), order);
            }

            if (float.TryParse(PreexponentialFactor, out var factor)) builder.PreexponentialFactor(factor);
            if (float.TryParse(ActivationEnergy, out var activationEnergy)) builder.ActivationEnergy(activationEnergy);
            if (float.TryParse(StandardHalfCellPotential, out var potential)) builder.StandardHalfCellPotential(potential);
            if (float.TryParse(EnthalpyChange, out var enthalpy)) builder.EnthalpyChange(enthalpy);
            if (IsReversible) builder.Reversible();
            return true;
        }

        private string GetError()
        {
            if (string.IsNullOrEmpty(Id)) return "Reaction ID is empty";
            if (Reactants.Count == 0) return "No reactants";
            return Products.Count == 0 ? "No products" : null;
        }
    }
}
