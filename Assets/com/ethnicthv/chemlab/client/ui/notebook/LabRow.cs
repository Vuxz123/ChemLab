using System;
using UnityEngine.UIElements;

namespace com.ethnicthv.chemlab.client.ui.notebook
{
    /// <summary>
    /// A line of a list: a name, and something about it at the end.
    /// </summary>
    public static class LabRow
    {
        public static VisualElement Make()
        {
            var row = new VisualElement();
            row.AddToClassList("lab-row");
            //Note: players name many things
            var text = new Label { name = "text", enableRichText = false, pickingMode = PickingMode.Ignore };
            text.AddToClassList("lab-row__text");
            var detail = new Label { name = "detail", pickingMode = PickingMode.Ignore };
            detail.AddToClassList("lab-row__detail");
            row.Add(text);
            row.Add(detail);
            return row;
        }

        /// <param name="row"> Made here </param>
        /// <param name="text"> Shown as it is </param>
        /// <param name="detail"> With rich tags, so never something that a player wrote </param>
        public static void Bind(VisualElement row, string text, string detail)
        {
            row.Q<Label>("text").text = text;
            LabField.SetText(row.Q<Label>("detail"), detail);
        }

        /// <summary>
        /// A line that does something when it is clicked, or when the enter key is pressed on it.
        /// </summary>
        public static VisualElement MakeChoice(string text, string detail, Action onChosen)
        {
            var row = Make();
            Bind(row, text, detail);
            row.focusable = true;
            row.AddManipulator(new Clickable(onChosen));
            row.RegisterCallback<NavigationSubmitEvent>(submit =>
            {
                submit.StopPropagation();
                onChosen();
            });
            return row;
        }
    }
}
