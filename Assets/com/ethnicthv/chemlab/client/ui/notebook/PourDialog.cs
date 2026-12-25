using System;
using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.api.ui.utility;
using UnityEngine.UIElements;

namespace com.ethnicthv.chemlab.client.ui.notebook
{
    /// <summary>
    /// Asks how much to pour from one container into another.
    /// </summary>
    public class PourDialog : Dialog, IPouringPanelController
    {
        // Compared with the whole container
        private const float Rounding = 1e-6f;

        private readonly LabField _amount;
        private readonly Label _advice;

        private IMixtureContainer _source;
        private IMixtureContainer _target;

        protected override VisualElement First => _amount;

        private float Available => _source.GetPourableVolume();
        private float Room => _target.GetMaxVolume() - _target.GetVolume();

        public PourDialog(VisualElement root, ScreenStack stack) : base(root, stack)
        {
            _amount = root.Q<LabField>("amount");
            _advice = root.Q<Label>("advice");
            _amount.Submitted += Pour;
            _amount.Changed += _ => _amount.Error = null;
            root.Q<Button>("pour-button").clicked += Pour;
        }

        public void SetupPanel(IMixtureContainer original, IMixtureContainer target)
        {
            _source = original;
            _target = target;
        }

        public override void OpenPanel()
        {
            _amount.Value = "";
            _amount.Error = null;
            _advice.text = UiText.AtMost(Amount.WriteVolume(Math.Min(Available, Room)));
            base.OpenPanel();
        }

        public override void OnHidden()
        {
            _source = _target = null;
        }

        public void Pour()
        {
            _amount.Error = FindProblem(out var liters);
            if (!string.IsNullOrEmpty(_amount.Error)) return;
            if (_source.TryPourInto(_target, liters)) ClosePanel();
            else _amount.Error = UiText.CannotPour;
        }

        private string FindProblem(out float liters)
        {
            liters = 0;
            if (IsGone(_source) || IsGone(_target)) return UiText.IsGone;
            if (!Amount.TryRead(_amount.Value, out var amount)) return UiText.NotAnAmount;
            liters = Amount.ToLiters(amount, Math.Min(Available, Room));
            if (liters <= Math.Min(Available, Room))
            {
                //Note: by rounding, what fills the target can be a little too much
                if (_target.GetVolume() + liters > _target.GetMaxVolume()) liters -= Rounding * _target.GetMaxVolume();
                return null;
            }

            return Available < Room
                ? UiText.OnlyThere(Amount.WriteVolume(Available))
                : UiText.OnlyRoomFor(Amount.WriteVolume(Room));
        }
    }
}
