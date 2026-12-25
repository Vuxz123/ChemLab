using System.Collections.Generic;
using com.ethnicthv.chemlab.client.api.ui.element;
using com.ethnicthv.chemlab.engine.api.element;
using UnityEngine;
using UnityEngine.UIElements;

namespace com.ethnicthv.chemlab.client.ui.notebook
{
    /// <summary>
    /// Opens a window for each element, so that the player can compare them.
    /// </summary>
    public class ElementWindows : IElementPanelManager
    {
        // In the units of the panel
        private const float Step = 40;

        // Then the next one is at the first place again
        private const int StepCount = 8;

        private readonly VisualElement _layer;
        private readonly VisualTreeAsset _asset;
        private readonly ScreenStack _stack;
        private readonly Dictionary<Element, ElementWindow> _open = new();
        private int _step;

        public IReadOnlyDictionary<Element, ElementWindow> Open => _open;

        /// <param name="layer"> The parent of all windows, not only of these </param>
        /// <param name="asset"> What a window of an element looks like </param>
        public ElementWindows(VisualElement layer, VisualTreeAsset asset, ScreenStack stack)
        {
            _layer = layer;
            _asset = asset;
            _stack = stack;
        }

        public void OpenNewPanel(Element element)
        {
            if (!_open.TryGetValue(element, out var window)) window = Create(element);
            window.OpenPanel();
        }

        private ElementWindow Create(Element element)
        {
            var root = _asset.Instantiate();
            _layer.Add(root);
            var window = new ElementWindow(root, _stack);
            window.SetupPanel(element);
            _step = _open.Count == 0 ? 0 : (_step + 1) % StepCount;
            //Note: to the left, as the first one is already near the right edge
            window.Shift(_step * Step * new Vector2(-1, 1));
            window.Closed += () =>
            {
                _open.Remove(element);
                root.RemoveFromHierarchy();
            };
            _open.Add(element, window);
            return window;
        }
    }
}
