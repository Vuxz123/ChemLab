using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.client.api.core;
using com.ethnicthv.chemlab.client.core.game;
using com.ethnicthv.chemlab.client.game.room;
using com.ethnicthv.chemlab.engine.equation;
using com.ethnicthv.chemlab.engine.molecule;
using UnityEngine.UIElements;

namespace com.ethnicthv.chemlab.client.ui.notebook
{
    /// <summary>
    /// Lists every compound, and shows the chosen one.
    /// </summary>
    public class CompoundsScreen : IScreen
    {
        // In milliseconds
        private const long ScrollDelay = 50;

        private readonly ITranslator _translator;
        private readonly Func<IEnumerable<Molecule>> _getMolecules;
        private readonly ListView _list;
        private readonly LabField _search;
        private readonly Label _emptyMessage;
        private readonly Button _addButton;

        private IVisualElementScheduledItem _scrolling;
        private List<Molecule> _all = new();
        private List<Molecule> _shown = new();

        public VisualElement Root { get; }

        public MoleculeView View { get; }

        public IReadOnlyList<Molecule> Shown => _shown;

        public Molecule Selected { get; private set; }

        /// <param name="getMolecules"> Asked each time the screen is shown </param>
        /// <param name="addToBottle"> What the button does with the chosen one </param>
        public CompoundsScreen(VisualElement root, ITranslator translator, Func<IEnumerable<Molecule>> getMolecules,
            Action<Molecule> addToBottle)
        {
            Root = root;
            _translator = translator;
            _getMolecules = getMolecules;
            View = root.Q<MoleculeView>();
            _emptyMessage = root.Q<Label>("empty-message");
            _emptyMessage.text = UiText.NothingFound;
            //Note: players name their own compounds
            root.Q<Label>("name").enableRichText = false;
            _addButton = root.Q<Button>("add-button");
            _addButton.SetEnabled(false);
            _addButton.clicked += () => addToBottle(Selected);

            _search = root.Q<LabField>("search");
            _search.Changed += Search;
            _search.Submitted += () =>
            {
                if (_shown.Count > 0) Select(_shown[0]);
            };

            _list = root.Q<ListView>("list");
            _list.makeItem = MakeRow;
            _list.bindItem = (row, index) => BindRow(row, _shown[index]);
            _list.selectionChanged += chosen =>
            {
                if (chosen.FirstOrDefault() is Molecule molecule) Select(molecule);
            };
            ShowList();
        }

        public void OnShown()
        {
            _all = _getMolecules().OrderBy(molecule => molecule.GetFullID(), StringComparer.Ordinal).ToList();
            Search(_search.Value);
            if (Selected != null)
            {
                View.Show(Selected.GetFormula());
                ScrollTo(_shown.IndexOf(Selected));
            }
            else if (_shown.Count > 0) Select(_shown[0]);
        }

        public void OnHidden()
        {
            View.ClearMolecule();
        }

        public void Search(string text)
        {
            _shown = string.IsNullOrWhiteSpace(text)
                ? _all
                : NameSearch.Find(_all, text, GetName, TextbookFormula.Write);
            ShowList();
            //Note: the best results are the first ones
            ScrollTo(0);
        }

        public void Select(Molecule molecule)
        {
            if (Selected == molecule) return;
            Selected = molecule;
            ShowDetails(CompoundDetails.Of(molecule));
            View.Show(molecule.GetFormula());
            _addButton.SetEnabled(true);
            MarkSelected();
            ScrollTo(_shown.IndexOf(molecule));
        }

        private void ShowList()
        {
            _list.itemsSource = _shown;
            _list.RefreshItems();
            _emptyMessage.style.display = _shown.Count == 0 ? DisplayStyle.Flex : DisplayStyle.None;
            MarkSelected();
        }

        private void MarkSelected()
        {
            var index = Selected == null ? -1 : _shown.IndexOf(Selected);
            _list.SetSelectionWithoutNotify(index < 0 ? Array.Empty<int>() : new[] { index });
        }

        private void ScrollTo(int index)
        {
            //Note: the list knows its size only after the next layout, and the last choice counts
            _scrolling?.Pause();
            if (index >= 0 && index < _shown.Count) _scrolling = _list.schedule.Execute(() => _list.ScrollToItem(index)).StartingIn(ScrollDelay);
        }

        private void ShowDetails(CompoundDetails details)
        {
            var name = Root.Q<Label>("name");
            name.text = GetName(Selected);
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

        private void SetRow(string name, string value)
        {
            Root.Q<PropertyRow>(name).Value = value;
        }

        private void SetBoilingRow(string name, string value, string unit)
        {
            var row = Root.Q<PropertyRow>(name);
            row.Value = value;
            row.Unit = value == UiText.NotAvailable ? null : unit;
        }

        private string GetName(Molecule molecule) => MoleculeNames.Get(_translator, molecule);

        private static VisualElement MakeRow()
        {
            var row = new VisualElement();
            row.AddToClassList("lab-row");
            var text = new Label { name = "text", enableRichText = false };
            text.AddToClassList("lab-row__text");
            var detail = new Label { name = "detail" };
            detail.AddToClassList("lab-row__detail");
            row.Add(text);
            row.Add(detail);
            return row;
        }

        private void BindRow(VisualElement row, Molecule molecule)
        {
            row.Q<Label>("text").text = GetName(molecule);
            row.Q<Label>("detail").text = CompoundDetails.WriteFormula(molecule);
        }
    }
}
