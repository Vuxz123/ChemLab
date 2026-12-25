using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using com.ethnicthv.chemlab.client.api.core;
using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.api.ui.contents;
using com.ethnicthv.chemlab.client.core.game;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;
using UnityEngine.UIElements;

namespace com.ethnicthv.chemlab.client.ui.notebook
{
    /// <summary>
    /// Lists what is in a vessel, and follows it while it changes.
    /// </summary>
    public class ContentWindow : Window, IContentPanelController
    {
        // In milliseconds
        private const long RefreshInterval = 250;

        private const float ZeroCelsius = 273.15f;

        private readonly ITranslator _translator;
        private readonly Func<IMixtureContainer, string> _getName;
        private readonly Action<Molecule> _openMolecule;
        private readonly ScrollView _list;
        private readonly Label _message;
        private readonly Dictionary<Molecule, VisualElement> _rows = new();
        private readonly IVisualElementScheduledItem _refreshing;
        private IMixtureContainer _container;

        /// <param name="getName"> What the vessel is called </param>
        /// <param name="openMolecule"> Shows a substance that the player has chosen </param>
        public ContentWindow(VisualElement root, ScreenStack stack, ITranslator translator,
            Func<IMixtureContainer, string> getName, Action<Molecule> openMolecule) : base(root, stack)
        {
            _translator = translator;
            _getName = getName;
            _openMolecule = openMolecule;
            _list = root.Q<ScrollView>("contents");
            _message = root.Q<Label>("message");
            _refreshing = root.schedule.Execute(Refresh).Every(RefreshInterval);
            _refreshing.Pause();
        }

        public void SetupMixtureToDisplay(IMixtureContainer mixtureContainer)
        {
            if (mixtureContainer == null) return;
            _container = mixtureContainer;
            SetTitle(_getName(mixtureContainer));
            ClearRows();
            Refresh();
        }

        public override void OnShown()
        {
            base.OnShown();
            _refreshing.ExecuteLater(RefreshInterval);
        }

        public override void OnHidden()
        {
            _refreshing.Pause();
            _container = null;
            ClearRows();
            base.OnHidden();
        }

        /// <summary>
        /// Look at the vessel again. What is still in it keeps its line.
        /// </summary>
        public void Refresh()
        {
            if (Dialog.IsGone(_container))
            {
                ShowNothing(UiText.IsGone);
                return;
            }

            var mixture = _container.GetMixture();
            if (mixture == null || mixture.GetMolecules().Count == 0)
            {
                ShowNothing(UiText.EmptyVessel);
                return;
            }

            Say(null);
            var volume = _container.GetVolume();
            SetRow("temperature", WriteCelsius(mixture.GetTemperature()), "°C");
            SetRow("volume", Amount.WriteVolume(volume), null);
            ShowSubstances(mixture, volume);
        }

        private void ShowSubstances(Mixture mixture, float volume)
        {
            var molecules = new HashSet<Molecule>(mixture.GetMolecules());
            foreach (var molecule in _rows.Keys.Where(molecule => !molecules.Contains(molecule)).ToList())
            {
                _rows[molecule].RemoveFromHierarchy();
                _rows.Remove(molecule);
            }

            //Note: lines that change their place while the player reads would be hard to follow
            foreach (var molecule in molecules.Where(molecule => !_rows.ContainsKey(molecule)).OrderByDescending(mixture.GetMoles).ToList())
            {
                var row = LabRow.MakeChoice(CompoundDetails.WriteName(_translator, molecule), null, () => _openMolecule(molecule));
                _rows.Add(molecule, row);
                _list.Add(row);
            }

            foreach (var (molecule, row) in _rows)
            {
                //Note: a mixture counts in moles per liter
                var amount = Amount.WriteMoles(mixture.GetMoles(molecule) * volume);
                LabField.SetText(row.Q<Label>("detail"), molecule.IsSolid() ? UiText.Solid(amount) : amount);
            }
        }

        private void ShowNothing(string message)
        {
            Say(message);
            SetRow("temperature", UiText.NotAvailable, null);
            SetRow("volume", Amount.WriteVolume(0), null);
            ClearRows();
        }

        private void Say(string message) => LabField.SetText(_message, message);

        private void SetRow(string name, string value, string unit)
        {
            var row = Root.Q<PropertyRow>(name);
            row.Value = value;
            row.Unit = unit;
        }

        private void ClearRows()
        {
            _list.Clear();
            _rows.Clear();
        }

        private static string WriteCelsius(float kelvin)
        {
            //Note: adding zero turns -0 into 0
            return (Math.Round(kelvin - ZeroCelsius, 1) + 0.0).ToString("0.#", CultureInfo.InvariantCulture);
        }
    }
}
