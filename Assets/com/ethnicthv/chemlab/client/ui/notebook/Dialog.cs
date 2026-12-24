using com.ethnicthv.chemlab.client.api.ui;
using UnityEngine;
using UnityEngine.UIElements;

namespace com.ethnicthv.chemlab.client.ui.notebook
{
    /// <summary>
    /// A window in the middle of the view. Clicks and the tab key stay in it.
    /// </summary>
    public abstract class Dialog : IScreen, IOpenablePanel, ICloseablePanel
    {
        private readonly ScreenStack _stack;

        public VisualElement Root { get; }

        /// <summary> What the player uses first </summary>
        protected abstract VisualElement First { get; }

        protected Dialog(VisualElement root, ScreenStack stack)
        {
            Root = root;
            _stack = stack;
            root.StretchToParentSize();
            root.style.display = DisplayStyle.None;
            root.Q<Button>("cancel-button").clicked += ClosePanel;
            root.RegisterCallback<NavigationMoveEvent>(KeepFocus, TrickleDown.TrickleDown);
        }

        public virtual void OpenPanel() => _stack.Open(this);

        public void ClosePanel() => _stack.Close(this);

        public virtual void OnShown() => First.Focus();

        public virtual void OnHidden() { }

        /// <returns> Whether it was destroyed, or never set </returns>
        protected static bool IsGone(object thing) => thing == null || thing is Object part && part == null;

        private void KeepFocus(NavigationMoveEvent move)
        {
            if (move.direction is not (NavigationMoveEvent.Direction.Next or NavigationMoveEvent.Direction.Previous)) return;
            var parts = Root.Query().Where(part => part.canGrabFocus && !part.delegatesFocus && part.tabIndex >= 0).ToList();
            if (parts.Count == 0) return;
            var index = parts.IndexOf(Root.focusController.focusedElement as VisualElement);
            var step = move.direction == NavigationMoveEvent.Direction.Next ? 1 : -1;
            //Note: without a focus in it, the first or the last one is next
            var next = index < 0 ? step > 0 ? 0 : parts.Count - 1 : (index + step + parts.Count) % parts.Count;
            parts[next].Focus();
            move.StopPropagation();
            Root.focusController.IgnoreEvent(move);
        }
    }
}
