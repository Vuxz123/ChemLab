using System;
using UnityEngine.UIElements;

namespace com.ethnicthv.chemlab.client.ui.notebook
{
    /// <summary>
    /// Asks before something is done that cannot be undone.
    /// </summary>
    public class ConfirmDialog : Dialog
    {
        private readonly Button _confirm;
        private Action _action;

        //Note: the enter key must not lose anything
        protected override VisualElement First => Root.Q("cancel-button");

        public ConfirmDialog(VisualElement root, ScreenStack stack) : base(root, stack)
        {
            _confirm = root.Q<Button>("confirm-button");
            _confirm.clicked += () =>
            {
                var action = _action;
                ClosePanel();
                action?.Invoke();
            };
        }

        public void Ask(string title, string text, string confirm, Action action)
        {
            Root.Q<Label>("title").text = title;
            Root.Q<Label>("text").text = text;
            _confirm.text = confirm;
            _action = action;
            OpenPanel();
        }

        public override void OnHidden() => _action = null;
    }
}
