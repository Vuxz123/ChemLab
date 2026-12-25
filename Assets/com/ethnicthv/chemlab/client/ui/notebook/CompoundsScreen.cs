using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.client.api.core;
using com.ethnicthv.chemlab.client.game.room;
using com.ethnicthv.chemlab.engine.equation;
using com.ethnicthv.chemlab.engine.molecule;
using UnityEngine.UIElements;

namespace com.ethnicthv.chemlab.client.ui.notebook
{
    /// <summary>
    /// Lists every compound, and shows the chosen one.
    /// </summary>
    public class CompoundsScreen : ListPage<Molecule>
    {
        private readonly ITranslator _translator;
        private readonly Func<IEnumerable<Molecule>> _getMolecules;
        private readonly Button _addButton;

        public MoleculeView View { get; }

        /// <param name="getMolecules"> Asked each time the screen is shown </param>
        /// <param name="addToBottle"> What the button does with the chosen one </param>
        public CompoundsScreen(VisualElement root, ITranslator translator, Func<IEnumerable<Molecule>> getMolecules,
            Action<Molecule> addToBottle) : base(root)
        {
            _translator = translator;
            _getMolecules = getMolecules;
            View = root.Q<MoleculeView>();
            _addButton = root.Q<Button>("add-button");
            _addButton.SetEnabled(false);
            _addButton.clicked += () => addToBottle(Selected);
        }

        public override void OnShown()
        {
            if (Selected != null) View.Show(Selected.GetFormula());
            base.OnShown();
        }

        public override void OnHidden()
        {
            View.ClearMolecule();
        }

        protected override IEnumerable<Molecule> GetAll()
        {
            return _getMolecules().OrderBy(molecule => molecule.GetFullID(), StringComparer.Ordinal);
        }

        protected override List<Molecule> Find(List<Molecule> all, string text)
        {
            return NameSearch.Find(all, text, GetName, TextbookFormula.Write);
        }

        protected override (string, string) Describe(Molecule molecule) => (GetName(molecule), CompoundDetails.WriteFormula(molecule));

        protected override void ShowDetails(Molecule molecule)
        {
            var details = CompoundDetails.Of(molecule);
            View.Show(molecule.GetFormula());
            _addButton.SetEnabled(true);
            Root.Q<Label>("name").text = GetName(molecule);
            SetRow("formula", details.Formula);
            SetRow("structure", details.Structure);
            SetRow("charge", details.Charge);
            SetRow("mass", details.Mass);
            SetRow("density", details.Density);
            SetBoilingRow("boiling-celsius", details.BoilingCelsius, "°C");
            SetBoilingRow("boiling-kelvin", details.BoilingKelvin, "K");
            Root.Q("boiling-kelvin").style.display =
                details.BoilingKelvin == UiText.NotAvailable ? DisplayStyle.None : DisplayStyle.Flex;
            SetRow("solid", details.IsSolid ? UiText.Yes : UiText.No);

            var tags = Root.Q("tags");
            tags.Clear();
            foreach (var tag in details.Tags.DefaultIfEmpty(UiText.NoTags))
            {
                var label = new Label(tag);
                label.AddToClassList("lab-tag");
                tags.Add(label);
            }
        }

        private void SetBoilingRow(string name, string value, string unit)
        {
            SetRow(name, value);
            Root.Q<PropertyRow>(name).Unit = value == UiText.NotAvailable ? null : unit;
        }

        private string GetName(Molecule molecule) => CompoundDetails.WriteName(_translator, molecule);
    }
}
