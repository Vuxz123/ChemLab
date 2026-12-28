using System;
using System.Collections.Generic;
using com.ethnicthv.chemlab.client.api.core;
using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.api.ui.contents;
using com.ethnicthv.chemlab.engine.molecule;
using UnityEngine.UIElements;

namespace com.ethnicthv.chemlab.client.ui.notebook
{
    /// <summary>
    /// Lists what a machine has found in a sample. The sample can change or be thrown away meanwhile.
    /// </summary>
    public class ContentWindow : Window, IContentPanelController
    {
        private readonly ITranslator _translator;
        private readonly Action<Molecule> _openMolecule;
        private readonly ScrollView _list;
        private readonly Label _message;

        /// <param name="openMolecule"> Shows a substance that the player has chosen </param>
        public ContentWindow(VisualElement root, ScreenStack stack, ITranslator translator, Action<Molecule> openMolecule) : base(root, stack)
        {
            _translator = translator;
            _openMolecule = openMolecule;
            _list = root.Q<ScrollView>("contents");
            _message = root.Q<Label>("message");
        }

        public void SetupResult(string title, IReadOnlyList<(Molecule Molecule, float Concentration)> found)
        {
            SetTitle(title);
            LabField.SetText(_message, found.Count == 0 ? UiText.NothingMeasured : null);
            _list.Clear();
            foreach (var (molecule, concentration) in found) _list.Add(MakeRow(molecule, Amount.WriteConcentration(concentration)));
        }

        private VisualElement MakeRow(Molecule molecule, string amount)
        {
            if (molecule != null) return LabRow.MakeChoice(CompoundDetails.WriteName(_translator, molecule), amount, () => _openMolecule(molecule));
            var row = LabRow.Make();
            LabRow.Bind(row, UiText.Unknown, amount);
            return row;
        }
    }
}
