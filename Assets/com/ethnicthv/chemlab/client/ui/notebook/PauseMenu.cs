using System;
using UnityEngine.UIElements;

namespace com.ethnicthv.chemlab.client.ui.notebook
{
    /// <summary>
    /// Stops the laboratory while it is open, also under the settings.
    /// </summary>
    public class PauseMenu : Dialog
    {
        private readonly Action<bool> _setPaused;

        protected override VisualElement First => Root.Q("cancel-button");

        public PauseMenu(VisualElement root, ScreenStack stack, Action<bool> setPaused) : base(root, stack)
        {
            _setPaused = setPaused;
        }

        public override void OnShown()
        {
            _setPaused(true);
            base.OnShown();
        }

        public override void OnHidden() => _setPaused(false);
    }
}
