using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.molecule;
using com.ethnicthv.chemlab.engine.reaction;

namespace com.ethnicthv.chemlab.client.ui.notebook
{
    /// <summary>
    /// The texts typed in the new reaction form. Checks them and makes the reaction they describe.
    /// </summary>
    public class ReactionForm
    {
        /// <summary> The error that belongs to no single field </summary>
        public const string Whole = "Reaction";

        /// <summary> One compound of the reaction </summary>
        public class Part
        {
            public string Compound;
            public string Ratio = "1";
            public string Order = "1";
        }

        public string Id;
        public IReadOnlyList<Part> Reactants = Array.Empty<Part>();
        public IReadOnlyList<Part> Products = Array.Empty<Part>();
        public IReadOnlyList<Part> Catalysts = Array.Empty<Part>();
        public string PreexponentialFactor;
        public string ActivationEnergy;
        public string EnthalpyChange;
        public string StandardHalfCellPotential;
        public bool IsReversible;

        /// <summary>
        /// The name that a field of a compound has in the errors.
        /// </summary>
        /// <param name="list"> As nameof(Reactants) </param>
        /// <param name="field"> As nameof(Part.Ratio) </param>
        public static string GetField(string list, int index, string field) => $"{list}.{index}.{field}";

        /// <summary>
        /// Nothing is registered if anything is wrong.
        /// </summary>
        /// <param name="find"> Finds the compound that the player means, or tells why not </param>
        /// <param name="errors"> By the name of the field </param>
        public bool TryCreate(Func<string, (Molecule Molecule, string Error)> find, out ReactingReaction reaction,
            out IReadOnlyDictionary<string, string> errors)
        {
            reaction = null;
            var reader = new FormReader();
            errors = reader.Errors;
            var id = reader.ReadText(nameof(Id), Id);
            if (ReactingReaction.GetAllReactions().Any(other => other.GetId() == id)) reader.Add(nameof(Id), UiText.IdIsTaken);
            if (Reactants.Count == 0) reader.Add(nameof(Reactants), UiText.NoReactants);
            if (Products.Count == 0) reader.Add(nameof(Products), UiText.NoProducts);

            var used = new HashSet<Molecule>();
            var reactants = Read(nameof(Reactants), Reactants, true, true, used);
            //Note: a catalyst that is also a reactant would have two orders
            var catalysts = Read(nameof(Catalysts), Catalysts, false, true, used);
            var products = Read(nameof(Products), Products, true, false, new HashSet<Molecule>());

            var factor = reader.ReadNumber(nameof(PreexponentialFactor), PreexponentialFactor, 0, UiText.NotAnAmount);
            var activationEnergy = reader.ReadNumber(nameof(ActivationEnergy), ActivationEnergy);
            var enthalpy = reader.ReadNumber(nameof(EnthalpyChange), EnthalpyChange);
            var potential = reader.ReadNumber(nameof(StandardHalfCellPotential), StandardHalfCellPotential);
            if (!reader.IsFine) return false;

            try
            {
                var builder = ReactingReaction.CreateBuilder().ID(id);
                foreach (var (molecule, ratio, order) in reactants) builder.AddReactant(molecule, ratio, order);
                foreach (var (molecule, ratio, _) in products) builder.AddProduct(molecule, ratio);
                foreach (var (molecule, _, order) in catalysts) builder.AddCatalyst(molecule, order);
                if (factor.HasValue) builder.PreexponentialFactor(factor.Value);
                if (activationEnergy.HasValue) builder.ActivationEnergy(activationEnergy.Value);
                if (potential.HasValue) builder.StandardHalfCellPotential(potential.Value);
                if (enthalpy.HasValue) builder.EnthalpyChange(enthalpy.Value);
                if (IsReversible) builder.Reversible();
                reaction = builder.Build();
                return true;
            }
            catch (Exception exception)
            {
                reader.Add(Whole, FormReader.GetReason(exception, id));
                return false;
            }

            List<(Molecule Molecule, int Ratio, int Order)> Read(string list, IReadOnlyList<Part> parts, bool hasRatio, bool hasOrder,
                ISet<Molecule> known)
            {
                var result = new List<(Molecule, int, int)>();
                for (var i = 0; i < parts.Count; i++)
                {
                    var field = GetField(list, i, nameof(Part.Compound));
                    var (molecule, error) = string.IsNullOrWhiteSpace(parts[i].Compound) ? (null, UiText.IsMissing) : find(parts[i].Compound);
                    if (molecule == null) reader.Add(field, error);
                    else if (!known.Add(molecule)) reader.Add(field, UiText.IsThereTwice);
                    //Note: a blank number is the usual one
                    var ratio = hasRatio ? reader.ReadWhole(GetField(list, i, nameof(Part.Ratio)), parts[i].Ratio, 1) ?? 1 : 1;
                    var order = hasOrder ? reader.ReadWhole(GetField(list, i, nameof(Part.Order)), parts[i].Order, 0) ?? 1 : 1;
                    result.Add((molecule, ratio, order));
                }

                return result;
            }
        }
    }
}
