using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.client.api.core;
using com.ethnicthv.chemlab.engine.molecule;
using UnityEngine.UIElements;

namespace com.ethnicthv.chemlab.client.ui.notebook
{
    /// <summary>
    /// Makes a new reaction, and writes its equation while the player chooses the compounds.
    /// </summary>
    public class NewReactionScreen : FormPage
    {
        private static readonly string[] Names =
        {
            nameof(ReactionForm.Id), nameof(ReactionForm.PreexponentialFactor), nameof(ReactionForm.ActivationEnergy),
            nameof(ReactionForm.EnthalpyChange), nameof(ReactionForm.StandardHalfCellPotential)
        };

        private static readonly string[] Lists =
            { nameof(ReactionForm.Reactants), nameof(ReactionForm.Products), nameof(ReactionForm.Catalysts) };

        private readonly ITranslator _translator;
        private readonly Func<IReadOnlyList<Molecule>> _getMolecules;
        private readonly Toggle _reversible;
        private readonly Label _equation;

        public NewReactionScreen(VisualElement root, ITranslator translator, Func<IReadOnlyList<Molecule>> getMolecules) : base(root)
        {
            _translator = translator;
            _getMolecules = getMolecules;
            _equation = root.Q<Label>("equation");
            _reversible = root.Q<Toggle>("reversible");
            _reversible.RegisterValueChangedCallback(_ => ShowEquation());
            foreach (var list in Lists)
                root.Q<Button>($"add-{list.ToLowerInvariant()}-button").clicked += () => AddPart(list).Q<LabField>("compound").Focus();
            Reset();
        }

        protected override IEnumerable<(string, LabField)> GetFields()
        {
            foreach (var name in Names) yield return (name, GetField(name));
            foreach (var list in Lists)
            {
                var rows = GetRows(list);
                for (var i = 0; i < rows.Count; i++)
                    foreach (var (name, field) in rows[i].GetFields())
                        yield return (ReactionForm.GetField(list, i, name), field);
            }
        }

        /// <param name="list"> As nameof(ReactionForm.Reactants) </param>
        public ReactionPartRow AddPart(string list)
        {
            var row = new ReactionPartRow(list != nameof(ReactionForm.Catalysts), list != nameof(ReactionForm.Products));
            row.Changed += ShowEquation;
            row.Removed += () =>
            {
                row.RemoveFromHierarchy();
                ShowEquation();
            };
            GetList(list).Add(row);
            ShowEquation();
            return row;
        }

        public override void Create()
        {
            var form = new ReactionForm
            {
                Id = GetField(nameof(ReactionForm.Id)).Value,
                Reactants = ReadParts(nameof(ReactionForm.Reactants)),
                Products = ReadParts(nameof(ReactionForm.Products)),
                Catalysts = ReadParts(nameof(ReactionForm.Catalysts)),
                PreexponentialFactor = GetField(nameof(ReactionForm.PreexponentialFactor)).Value,
                ActivationEnergy = GetField(nameof(ReactionForm.ActivationEnergy)).Value,
                EnthalpyChange = GetField(nameof(ReactionForm.EnthalpyChange)).Value,
                StandardHalfCellPotential = GetField(nameof(ReactionForm.StandardHalfCellPotential)).Value,
                IsReversible = _reversible.value
            };
            var all = _getMolecules();
            var isCreated = form.TryCreate(text => CompoundFinder.Find(_translator, all, text), out var reaction, out var errors);
            ShowErrors(errors);
            if (!isCreated) return;
            Reset();
            Say(UiText.IsAdded(ReactionText.WriteName(reaction)));
        }

        private void Reset()
        {
            foreach (var name in Names) GetField(name).Value = "";
            _reversible.SetValueWithoutNotify(false);
            foreach (var list in Lists) GetList(list).Clear();
            AddPart(nameof(ReactionForm.Reactants));
            AddPart(nameof(ReactionForm.Products));
        }

        private void ShowEquation()
        {
            var all = _getMolecules();
            _equation.text = ReactionText.WriteEquation(ReadSide(nameof(ReactionForm.Reactants)), ReadSide(nameof(ReactionForm.Products)),
                _reversible.value);
            return;

            IEnumerable<(Molecule, int)> ReadSide(string list)
            {
                return ReadParts(list).Select(part => (CompoundFinder.Find(_translator, all, part.Compound).Molecule,
                    int.TryParse(part.Ratio, out var ratio) ? ratio : 1));
            }
        }

        private VisualElement GetList(string list) => Root.Q(list.ToLowerInvariant());

        private List<ReactionPartRow> GetRows(string list) => GetList(list).Children().OfType<ReactionPartRow>().ToList();

        private List<ReactionForm.Part> ReadParts(string list) => GetRows(list).Select(row => row.Read()).ToList();
    }
}
