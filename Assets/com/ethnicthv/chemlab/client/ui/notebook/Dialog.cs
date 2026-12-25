using System.Collections.Generic;
using com.ethnicthv.chemlab.client.api.ui;
using UnityEngine;
using UnityEngine.UIElements;

namespace com.ethnicthv.chemlab.client.ui.notebook
{
    /// <summary>
    /// A window in the middle of the view. Clicks, the tab key and the arrow keys stay in it.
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
        internal static bool IsGone(object thing) => thing == null || thing is Object part && part == null;

        private void KeepFocus(NavigationMoveEvent move)
        {
            var parts = new List<VisualElement>();
            FindParts(Root, parts);
            if (parts.Count == 0) return;
            var focused = Root.focusController.focusedElement as VisualElement;
            var index = focused == null ? -1 : parts.FindIndex(part => part == focused || part.Contains(focused));
            var isTab = move.direction is NavigationMoveEvent.Direction.Next or NavigationMoveEvent.Direction.Previous;
            var isSideways = move.direction is NavigationMoveEvent.Direction.Left or NavigationMoveEvent.Direction.Right;
            if (!isTab && index >= 0 && (parts[index] is (TextField or BaseVerticalCollectionView) || isSideways && parts[index] is Slider))
            {
                //Note: they use the arrow keys themselves
                Root.focusController.IgnoreEvent(move);
                return;
            }

            var step = move.direction is NavigationMoveEvent.Direction.Previous or NavigationMoveEvent.Direction.Up
                or NavigationMoveEvent.Direction.Left ? -1 : 1;
            //Note: without a focus in it, the first or the last one is next
            var next = index < 0 ? step > 0 ? 0 : parts.Count - 1 : (index + step + parts.Count) % parts.Count;
            parts[next].Focus();
            move.StopPropagation();
            Root.focusController.IgnoreEvent(move);
        }

        // In the order of the tab key
        private static void FindParts(VisualElement element, List<VisualElement> parts)
        {
            //Note: text fields, lists and buttons are one part each, whatever they are made of
            var isWhole = element is BindableElement || !element.delegatesFocus;
            if (isWhole && element.canGrabFocus && element.tabIndex >= 0)
            {
                parts.Add(element);
                return;
            }

            foreach (var child in element.hierarchy.Children()) FindParts(child, parts);
        }
    }
}
