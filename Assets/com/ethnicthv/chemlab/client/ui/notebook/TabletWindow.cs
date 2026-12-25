using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.molecule;
using UnityEngine.UIElements;

namespace com.ethnicthv.chemlab.client.ui.notebook
{
    /// <summary>
    /// The screen of the tablet, with its apps. It only calculates with what the player writes or takes a photo of.
    /// </summary>
    public class TabletWindow : Window
    {
        private const float MillilitersPerLiter = 1000;

        // In kelvins
        private const float RoomTemperature = 298;

        private readonly Func<string, (Molecule Molecule, string Error)> _find;
        private readonly Dictionary<string, VisualElement> _pages;
        private readonly VisualElement _substance;
        private readonly LabField _name;
        private readonly LabField _grams;
        private readonly LabField _moles;
        private readonly LabField _concentration;
        private readonly LabField _volume;
        private readonly LabField _stock;
        private readonly LabField _wanted;
        private readonly LabField _wantedVolume;
        private Molecule _molecule;

        // Whether the player has written the moles, and not the grams
        private bool _knowsMoles;

        /// <summary> The app that is open, "home" if there is none </summary>
        public string Page { get; private set; }

        /// <param name="find"> The substance with a name, a formula or a label, or what is wrong </param>
        public TabletWindow(VisualElement root, ScreenStack stack, Func<string, (Molecule, string)> find) : base(root, stack)
        {
            _find = find;
            _pages = new[] { "home", "moles", "solution", "dilution" }.ToDictionary(page => page, page => root.Q(page + "-page"));
            _substance = root.Q("substance-part");
            _name = root.Q<LabField>("substance");
            _grams = root.Q<LabField>("grams");
            _moles = root.Q<LabField>("amount");
            _concentration = root.Q<LabField>("concentration");
            _volume = root.Q<LabField>("volume");
            _stock = root.Q<LabField>("stock");
            _wanted = root.Q<LabField>("wanted");
            _wantedVolume = root.Q<LabField>("wanted-volume");

            foreach (var page in _pages.Keys.Where(page => page != "home")) root.Q<Button>(page + "-app").clicked += () => Show(page);
            root.Q<Button>("home-button").clicked += () => Show("home");
            _name.Changed += _ => FindSubstance(false);
            _name.Submitted += () => FindSubstance(true);
            _grams.Changed += _ => CalculateMoles(false);
            _moles.Changed += _ => CalculateMoles(true);
            foreach (var field in new[] { _concentration, _volume }) field.Changed += _ => CalculateSolution();
            foreach (var field in new[] { _stock, _wanted, _wantedVolume }) field.Changed += _ => CalculateDilution();
            ShowSubstance();
            CalculateSolution();
            CalculateDilution();
            Show("home");
        }

        public void Show(string page)
        {
            Page = page;
            foreach (var (name, element) in _pages) element.style.display = name == page ? DisplayStyle.Flex : DisplayStyle.None;
            _substance.style.display = page is "moles" or "solution" ? DisplayStyle.Flex : DisplayStyle.None;
            Root.Q("home-button").style.display = page == "home" ? DisplayStyle.None : DisplayStyle.Flex;
            SetTitle(page == "home" ? UiText.TabletTitle : Root.Q<Button>(page + "-app").text);
        }

        /// <summary>
        /// Open the app that needs a substance, with what is written on a label.
        /// </summary>
        public void ShowPhoto(string label)
        {
            if (Page is not ("moles" or "solution")) Show("moles");
            _name.Value = label;
            FindSubstance(true);
            OpenPanel();
        }

        /// <param name="isDone"> While the player still types, a part of a name is not wrong </param>
        private void FindSubstance(bool isDone)
        {
            var (molecule, error) = _find(_name.Value);
            _molecule = molecule;
            _name.Error = isDone ? error : null;
            ShowSubstance();
            CalculateMoles(_knowsMoles);
            CalculateSolution();
        }

        private void ShowSubstance()
        {
            Set("formula", _molecule == null ? null : CompoundDetails.WriteFormula(_molecule), null);
            Set("molar-mass", _molecule == null ? null : CompoundDetails.Of(_molecule).Mass, "g/mol");
        }

        private void CalculateMoles(bool knowsMoles)
        {
            _knowsMoles = knowsMoles;
            var (known, other) = knowsMoles ? (_moles, _grams) : (_grams, _moles);
            other.Error = null;
            other.Value = TryRead(known, out var amount) && _molecule != null
                ? Amount.WriteNumber(knowsMoles ? amount * _molecule.GetMass() : amount / _molecule.GetMass())
                : "";
        }

        private void CalculateSolution()
        {
            //Note: both are read, so that both can tell what is wrong
            var isKnown = TryRead(_concentration, out var concentration) & TryRead(_volume, out var milliliters) && _molecule != null;
            var moles = concentration * milliliters / MillilitersPerLiter;
            var grams = isKnown ? moles * _molecule.GetMass() : 0;
            Set("solution-moles", isKnown ? Amount.WriteNumber(moles) : null, "mol");
            Set("solution-grams", isKnown ? Amount.WriteNumber(grams) : null, "g");
            //Note: nobody measures a gas like this
            var isLiquid = isKnown && !_molecule.IsSolid() && _molecule.GetBoilingPoint() > RoomTemperature;
            Root.Q("solution-liquid").style.display = isLiquid ? DisplayStyle.Flex : DisplayStyle.None;
            if (isLiquid) Set("solution-liquid", Amount.WriteNumber(MillilitersPerLiter * grams / _molecule.GetDensity()), "mL");
        }

        private void CalculateDilution()
        {
            var isKnown = TryRead(_stock, out var stock) & TryRead(_wanted, out var wanted) & TryRead(_wantedVolume, out var milliliters);
            if (isKnown && wanted > stock)
            {
                _wanted.Error = UiText.NotStronger;
                isKnown = false;
            }

            Set("dilution-stock", isKnown ? Amount.WriteNumber(milliliters * wanted / stock) : null, "mL");
            Set("dilution-water", isKnown ? Amount.WriteNumber(milliliters) : null, "mL");
        }

        private static bool TryRead(LabField field, out float amount)
        {
            var reader = new FormReader();
            var number = reader.ReadNumber(field.name, field.Value, 0, UiText.NotAnAmount);
            field.Error = reader.Errors.GetValueOrDefault(field.name);
            amount = number ?? 0;
            return number != null;
        }

        private void Set(string row, string value, string unit)
        {
            var property = Root.Q<PropertyRow>(row);
            property.Value = value ?? UiText.Unknown;
            property.Unit = value == null ? null : unit;
        }
    }
}
