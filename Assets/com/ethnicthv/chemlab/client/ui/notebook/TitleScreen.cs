using System;
using UnityEngine.UIElements;

namespace com.ethnicthv.chemlab.client.ui.notebook
{
    /// <summary>
    /// The first page. The laboratory waits until the player enters it, the escape key does not close it.
    /// </summary>
    public class TitleScreen : IScreen
    {
        private readonly Action<bool> _setPaused;
        private readonly Button _start;

        public VisualElement Root { get; }

        public bool CanBeLeft => false;

        public TitleScreen(VisualElement root, ScreenStack stack, Action<bool> setPaused)
        {
            Root = root;
            _setPaused = setPaused;
            root.StretchToParentSize();
            root.style.display = DisplayStyle.None;
            _start = root.Q<Button>("start-button");
            _start.clicked += () => stack.Close(this);
        }

        public void OnShown()
        {
            _setPaused(true);
            _start.Focus();
        }

        public void OnHidden() => _setPaused(false);
    }
}
