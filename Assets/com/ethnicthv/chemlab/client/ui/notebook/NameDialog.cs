using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.api.ui.utility;
using UnityEngine.UIElements;

namespace com.ethnicthv.chemlab.client.ui.notebook
{
    /// <summary>
    /// Asks for the text of a label. Without a text, the label is taken off.
    /// </summary>
    public class NameDialog : Dialog, INamingPanelController
    {
        private readonly LabField _name;

        private IHasName _target;

        protected override VisualElement First => _name;

        public NameDialog(VisualElement root, ScreenStack stack) : base(root, stack)
        {
            _name = root.Q<LabField>("name");
            _name.Submitted += Rename;
            root.Q<Button>("write-button").clicked += Rename;
        }

        public void SetupPanel(IHasName target)
        {
            _target = target;
        }

        public override void OpenPanel()
        {
            _name.Value = _target.GetName();
            _name.Error = null;
            base.OpenPanel();
        }

        public override void OnHidden()
        {
            _target = null;
        }

        public void Rename()
        {
            if (IsGone(_target))
            {
                _name.Error = UiText.IsGone;
                return;
            }

            var target = _target;
            //Note: closed first, the name may open another dialog
            ClosePanel();
            target.SetName(_name.Value.Trim());
        }
    }
}
