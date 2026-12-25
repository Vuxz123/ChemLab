using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using com.ethnicthv.chemlab.client.api.core;
using com.ethnicthv.chemlab.client.core.game;
using com.ethnicthv.chemlab.engine.api.molecule;
using com.ethnicthv.chemlab.engine.formula;
using UnityEngine.UIElements;

namespace com.ethnicthv.chemlab.client.ui.notebook
{
    /// <summary>
    /// Makes a new compound out of its structure, and draws it while the player writes.
    /// </summary>
    public class NewCompoundScreen : FormPage
    {
        private static readonly string[] Names =
        {
            nameof(CompoundForm.Id), nameof(CompoundForm.Name), nameof(CompoundForm.Formula), nameof(CompoundForm.Density),
            nameof(CompoundForm.BoilingPoint), nameof(CompoundForm.DipoleMoment), nameof(CompoundForm.SpecificHeatCapacity),
            nameof(CompoundForm.MolarHeatCapacity), nameof(CompoundForm.LatentHeat), nameof(CompoundForm.LiquidColor),
            nameof(CompoundForm.GasColor), nameof(CompoundForm.SolidColor), nameof(CompoundForm.BurningColor),
            nameof(CompoundForm.BurnIntensity)
        };

        private readonly ITranslator _translator;
        private readonly DropdownField _unit;
        private readonly Dictionary<MoleculeTag, Toggle> _tags = new();
        private Formula _formula;

        public MoleculeView View { get; }

        public NewCompoundScreen(VisualElement root, ITranslator translator) : base(root)
        {
            _translator = translator;
            View = root.Q<MoleculeView>();
            _unit = root.Q<DropdownField>("boiling-unit");
            _unit.choices = new List<string> { "°C", "K" };
            _unit.index = 0;
            var tags = root.Q("tags");
            foreach (var tag in Enum.GetValues(typeof(MoleculeTag)).Cast<MoleculeTag>())
            {
                var toggle = new Toggle { text = CompoundDetails.WriteTag(tag) };
                toggle.AddToClassList("lab-toggle");
                tags.Add(toggle);
                _tags.Add(tag, toggle);
            }

            GetField(nameof(CompoundForm.Formula)).Changed += _ => ShowFormula();
            ShowFormula();
        }

        public override void OnShown()
        {
            base.OnShown();
            if (_formula != null) View.Show(_formula);
        }

        public override void OnHidden() => View.ClearMolecule();

        protected override IEnumerable<(string, LabField)> GetFields() => Names.Select(name => (name, GetField(name)));

        public override void Create()
        {
            var form = new CompoundForm
            {
                Id = Read(nameof(CompoundForm.Id)),
                Name = Read(nameof(CompoundForm.Name)),
                Formula = Read(nameof(CompoundForm.Formula)),
                Density = Read(nameof(CompoundForm.Density)),
                BoilingPoint = Read(nameof(CompoundForm.BoilingPoint)),
                IsBoilingPointInKelvins = _unit.index == 1,
                DipoleMoment = Read(nameof(CompoundForm.DipoleMoment)),
                SpecificHeatCapacity = Read(nameof(CompoundForm.SpecificHeatCapacity)),
                MolarHeatCapacity = Read(nameof(CompoundForm.MolarHeatCapacity)),
                LatentHeat = Read(nameof(CompoundForm.LatentHeat)),
                LiquidColor = Read(nameof(CompoundForm.LiquidColor)),
                GasColor = Read(nameof(CompoundForm.GasColor)),
                SolidColor = Read(nameof(CompoundForm.SolidColor)),
                BurningColor = Read(nameof(CompoundForm.BurningColor)),
                BurnIntensity = Read(nameof(CompoundForm.BurnIntensity)),
                Tags = _tags.Where(entry => entry.Value.value).Select(entry => entry.Key).ToArray()
            };
            var isCreated = form.TryCreate(out var molecule, out var errors);
            ShowErrors(errors);
            if (!isCreated) return;
            var name = form.Name.Trim();
            MoleculeNames.Add(_translator, molecule, name);
            foreach (var (_, field) in GetFields()) field.Value = "";
            foreach (var toggle in _tags.Values) toggle.SetValueWithoutNotify(false);
            _unit.index = 0;
            ShowFormula();
            Say(UiText.IsAdded(name));
        }

        private string Read(string name) => GetField(name).Value;

        private void ShowFormula()
        {
            var field = GetField(nameof(CompoundForm.Formula));
            field.Error = null;
            var (mass, charge) = ("", "");
            if (CompoundForm.TryReadFormula(field.Value, out _formula))
            {
                View.Show(_formula);
                var atoms = _formula.GetAtoms();
                mass = atoms.Sum(atom => atom.GetMass()).ToString("F2", CultureInfo.InvariantCulture);
                var sum = (int)Math.Round(atoms.Sum(atom => atom.FormalCharge));
                charge = sum == 0 ? "0" : Math.Abs(sum) + (sum > 0 ? "+" : "-");
            }
            else View.ClearMolecule();

            var row = Root.Q<PropertyRow>("mass");
            row.Value = mass;
            row.Unit = mass.Length == 0 ? null : "g/mol";
            Root.Q<PropertyRow>("charge").Value = charge;
        }
    }
}
