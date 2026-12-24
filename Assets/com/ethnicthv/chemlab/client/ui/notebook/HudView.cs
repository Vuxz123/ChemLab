using System.Collections.Generic;
using UnityEngine.UIElements;

namespace com.ethnicthv.chemlab.client.ui.notebook
{
    /// <summary>
    /// The point in the middle of the view, and what can be done with what is there.
    /// </summary>
    public class HudView
    {
        private const string ActivePointClass = "hud__point--on";

        private readonly VisualElement _hand;
        private readonly VisualElement _point;
        private readonly VisualElement _tooltip;
        private readonly Label _name;
        private readonly Label _labels;
        private readonly Label _message;
        private readonly VisualElement _hints;

        public HudView(VisualElement root)
        {
            _hand = root.Q("hand");
            _point = root.Q("point");
            _tooltip = root.Q("tooltip");
            _name = root.Q<Label>("tooltip-name");
            _labels = root.Q<Label>("tooltip-labels");
            _message = root.Q<Label>("message");
            _hints = root.Q("hints");
            //Note: players write the labels, and the names of tools
            _name.enableRichText = false;
            _labels.enableRichText = false;
        }

        /// <param name="isActive"> Whether there is something to use in the middle of the view </param>
        public void Point(bool isActive)
        {
            _point.EnableInClassList(ActivePointClass, isActive);
        }

        /// <param name="target"> What is in the middle of the view, null if nothing </param>
        /// <param name="hints"> What the player can do </param>
        /// <param name="message"> What has just happened </param>
        /// <param name="labels"> What the player has written on it </param>
        public void Show(string target, IEnumerable<KeyHint> hints, string message, string labels = null)
        {
            _hand.style.display = DisplayStyle.Flex;
            LabField.SetText(_name, target);
            LabField.SetText(_labels, labels);
            LabField.SetText(_message, message);
            SetVisible(_tooltip, !string.IsNullOrEmpty(target) || !string.IsNullOrEmpty(labels));
            ShowHints(hints);
        }

        public void Hide()
        {
            _hand.style.display = DisplayStyle.None;
        }

        //Note: it is called in every frame, so the elements are used again
        private void ShowHints(IEnumerable<KeyHint> hints)
        {
            var count = 0;
            foreach (var hint in hints)
            {
                if (count == _hints.childCount) _hints.Add(MakeHint());
                var element = _hints[count++];
                SetVisible(element, true);
                ((Label)element[0]).text = hint.Key;
                ((Label)element[1]).text = hint.Action;
            }

            for (var i = count; i < _hints.childCount; i++) SetVisible(_hints[i], false);
        }

        private static VisualElement MakeHint()
        {
            var hint = new VisualElement { pickingMode = PickingMode.Ignore };
            hint.AddToClassList("hud__hint");
            hint.Add(MakeLabel("lab-key"));
            var action = MakeLabel("lab-hud-text");
            action.AddToClassList("hud__action");
            hint.Add(action);
            return hint;
        }

        private static Label MakeLabel(string className)
        {
            var label = new Label { pickingMode = PickingMode.Ignore, enableRichText = false };
            label.AddToClassList(className);
            return label;
        }

        private static void SetVisible(VisualElement element, bool isVisible)
        {
            element.style.display = isVisible ? DisplayStyle.Flex : DisplayStyle.None;
        }
    }
}
