using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.client.api.ui.utility;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;
using UnityEngine.UIElements;

namespace com.ethnicthv.chemlab.client.ui.notebook
{
    /// <summary>
    /// Puts an amount of a compound in the empty containers that the player chooses.
    /// </summary>
    public class AddToBottleDialog : Dialog, IAddMoleculePanelController
    {
        private readonly Func<Molecule, IReadOnlyList<BottleChoice>> _findBottles;
        private readonly Func<Molecule, string> _getName;
        private readonly LabField _amount;
        private readonly Label _title;
        private readonly Label _advice;
        private readonly ScrollView _bottles;

        private Molecule _molecule;
        private List<BottleChoice> _shown = new();

        public IReadOnlyList<BottleChoice> Shown => _shown;

        protected override VisualElement First => _amount;

        /// <param name="findBottles"> Everything that can hold a compound </param>
        /// <param name="getName"> The name of a compound for players </param>
        public AddToBottleDialog(VisualElement root, ScreenStack stack, Func<Molecule, IReadOnlyList<BottleChoice>> findBottles,
            Func<Molecule, string> getName) : base(root, stack)
        {
            _findBottles = findBottles;
            _getName = getName;
            _amount = root.Q<LabField>("amount");
            _title = root.Q<Label>("title");
            _title.enableRichText = false;
            _advice = root.Q<Label>("advice");
            _bottles = root.Q<ScrollView>("bottles");
            _amount.Submitted += AddToFirst;
            _amount.Changed += _ => _amount.Error = null;
        }

        public void SetupPanel(Molecule molecule)
        {
            _molecule = molecule;
        }

        public override void OpenPanel()
        {
            _title.text = _getName(_molecule);
            _amount.Value = "";
            _amount.Error = null;
            _amount.Unit = _molecule.IsSolid() ? "mol" : "mL";
            ShowBottles();
            base.OpenPanel();
        }

        public void AddToFirst()
        {
            if (_shown.Count > 0) AddTo(0);
        }

        /// <param name="index"> Of the shown containers </param>
        public void AddTo(int index)
        {
            var bottle = _shown[index];
            _amount.Error = FindProblem(bottle, out var amount);
            if (!string.IsNullOrEmpty(_amount.Error)) return;
            if (_molecule.IsSolid()) bottle.Solid.AddSolidMolecule(_molecule, amount);
            else bottle.Liquid.SetMixtureAndVolume(Mixture.Pure(_molecule), amount);
            ShowBottles();
            _amount.Focus();
        }

        private string FindProblem(BottleChoice bottle, out float amount)
        {
            if (!Amount.TryRead(_amount.Value, out amount)) return UiText.NotAnAmount;
            //Note: something may have been poured in while the dialog was open
            if (!IsFree(bottle)) return UiText.NotEmptyAnymore;
            if (_molecule.IsSolid()) return null;
            var most = bottle.Liquid.GetMaxVolume();
            amount = Amount.ToLiters(amount, most);
            return amount > most ? UiText.OnlyRoomFor(Amount.WriteVolume(most)) : null;
        }

        private bool IsFree(BottleChoice bottle)
        {
            return _molecule.IsSolid()
                ? !IsGone(bottle.Solid) && bottle.Solid.IsSolidEmpty()
                : !IsGone(bottle.Liquid) && bottle.Liquid.IsEmpty();
        }

        private void ShowBottles()
        {
            _shown = _findBottles(_molecule).Where(IsFree).ToList();
            _advice.text = _shown.Count == 0 ? UiText.NoEmptyBottle : UiText.ChooseBottle;
            _bottles.Clear();
            for (var i = 0; i < _shown.Count; i++) _bottles.Add(MakeRow(i));
        }

        private VisualElement MakeRow(int index)
        {
            var row = new VisualElement { focusable = true };
            row.AddToClassList("lab-row");
            var name = new Label(_shown[index].Name) { enableRichText = false, pickingMode = PickingMode.Ignore };
            name.AddToClassList("lab-row__text");
            row.Add(name);
            if (!_molecule.IsSolid())
            {
                var room = new Label(Amount.WriteVolume(_shown[index].Liquid.GetMaxVolume())) { pickingMode = PickingMode.Ignore };
                room.AddToClassList("lab-row__detail");
                row.Add(room);
            }

            row.AddManipulator(new Clickable(() => AddTo(index)));
            row.RegisterCallback<NavigationSubmitEvent>(submit =>
            {
                submit.StopPropagation();
                AddTo(index);
            });
            return row;
        }
    }
}
