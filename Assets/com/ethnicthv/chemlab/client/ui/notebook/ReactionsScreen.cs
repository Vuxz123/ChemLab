using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using com.ethnicthv.chemlab.client.api.core;
using com.ethnicthv.chemlab.client.game.room;
using com.ethnicthv.chemlab.engine.api.reaction;
using com.ethnicthv.chemlab.engine.equation;
using com.ethnicthv.chemlab.engine.molecule;
using UnityEngine.UIElements;

namespace com.ethnicthv.chemlab.client.ui.notebook
{
    /// <summary>
    /// Lists every reaction, and shows the equation of the chosen one.
    /// </summary>
    public class ReactionsScreen : ListPage<IReactingReaction>
    {
        private readonly ITranslator _translator;
        private readonly Func<IEnumerable<IReactingReaction>> _getReactions;

        public ReactionsScreen(VisualElement root, ITranslator translator, Func<IEnumerable<IReactingReaction>> getReactions) : base(root)
        {
            _translator = translator;
            _getReactions = getReactions;
        }

        protected override IEnumerable<IReactingReaction> GetAll()
        {
            return _getReactions().OrderBy(reaction => reaction.GetId(), StringComparer.Ordinal);
        }

        /// <summary> By its own name, or by a compound in it </summary>
        protected override List<IReactingReaction> Find(List<IReactingReaction> all, string text)
        {
            var named = NameSearch.Find(all, text, ReactionText.WriteName, _ => null);
            var molecules = all.SelectMany(GetMolecules).Distinct();
            var found = NameSearch.Find(molecules, text, GetName, TextbookFormula.Write).ToHashSet();
            return named.Union(all.Where(reaction => GetMolecules(reaction).Any(found.Contains))).ToList();
        }

        protected override (string, string) Describe(IReactingReaction reaction) => (ReactionText.WriteName(reaction), null);

        protected override void ShowDetails(IReactingReaction reaction)
        {
            Root.Q<Label>("name").text = ReactionText.WriteName(reaction);
            Root.Q<Label>("equation").text = ReactionText.WriteEquation(reaction);
            SetRow("enthalpy", reaction.GetEnthalpyChange().ToString("0.##", CultureInfo.InvariantCulture));
            ShowMolecules("reactants", reaction.GetReactants());
            ShowMolecules("products", reaction.GetProducts());
            var catalysts = ReactionText.GetCatalysts(reaction);
            ShowMolecules("catalysts", catalysts);
            Root.Q("catalyst-part").style.display = catalysts.Count > 0 ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private void ShowMolecules(string list, IEnumerable<Molecule> molecules)
        {
            var element = Root.Q(list);
            element.Clear();
            foreach (var molecule in molecules)
            {
                var row = LabRow.Make();
                LabRow.Bind(row, GetName(molecule), CompoundDetails.WriteFormula(molecule));
                element.Add(row);
            }
        }

        private static IEnumerable<Molecule> GetMolecules(IReactingReaction reaction)
        {
            return reaction.GetReactants().Concat(reaction.GetProducts()).Concat(reaction.GetOrders().Keys);
        }

        private string GetName(Molecule molecule) => CompoundDetails.WriteName(_translator, molecule);
    }
}
