using System.Collections.Generic;
using UnityEngine.UIElements;

namespace com.ethnicthv.chemlab.client.ui.notebook
{
    /// <summary>
    /// Which key does what.
    /// </summary>
    public class ControlsDialog : Dialog
    {
        /// <summary> For each action of the input </summary>
        public static readonly IReadOnlyDictionary<string, KeyHint> Keys = new Dictionary<string, KeyHint>
        {
            ["Walk"] = new("W A S D", "Walk, also with the arrow keys"),
            ["Run"] = new("Shift", "Run"),
            ["MouseMove"] = new("Mouse", "Look around"),
            ["Interact"] = new("Left", "Take a tool, put it down, touch a switch or a door"),
            ["Use"] = new("Hold right", "Use the tool in the hand on what you look at"),
            ["Operate"] = new("E", "Switch, open or close it"),
            ["Options"] = new("F", "More that can be done with it"),
            ["Level"] = new("Hold C", "Bring the eyes to the level of a liquid, to read the marks"),
            ["Find"] = new("Q", "Find something in the laboratory"),
            ["Time"] = new("T", "Make the time faster"),
            ["Cursor"] = new("Tab", "Free the pointer, and back"),
            ["Back"] = new("Esc", "Close what is open, or pause")
        };

        protected override VisualElement First => Root.Q("cancel-button");

        public ControlsDialog(VisualElement root, ScreenStack stack) : base(root, stack)
        {
            var list = root.Q("keys");
            foreach (var hint in Keys.Values)
            {
                var row = new VisualElement();
                row.AddToClassList("controls__row");
                var place = new VisualElement();
                place.AddToClassList("controls__keys");
                place.Add(MakeLabel(hint.Key, "lab-key"));
                row.Add(place);
                row.Add(MakeLabel(hint.Action, "controls__action"));
                list.Add(row);
            }
        }

        private static Label MakeLabel(string text, string className)
        {
            var label = new Label(text);
            label.AddToClassList(className);
            return label;
        }
    }
}
