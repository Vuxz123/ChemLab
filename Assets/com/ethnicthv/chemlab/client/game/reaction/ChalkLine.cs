using TMPro;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.game.reaction
{
    /// <summary>
    /// A line of text on the board that is written letter by letter.
    /// </summary>
    [RequireComponent(typeof(TextMeshPro))]
    public class ChalkLine : MonoBehaviour
    {
        private const float LettersPerSecond = 28;

        // Compared to the size of the letters
        private const float ConditionSize = 0.68f;
        private const float DashOverlap = 0.12f;
        private const int MostDashes = 24;

        private TextMeshPro _text;
        private string _shown = "";
        private float _letters;

        private TextMeshPro Text => _text != null ? _text : _text = GetComponent<TextMeshPro>();

        public bool IsWriting { get; private set; }

        /// <param name="text"> With rich tags. The same text again is not written again </param>
        public void Write(string text)
        {
            if (text == _shown) return;
            _shown = text;
            Text.text = text;
            Text.maxVisibleCharacters = 0;
            _letters = 0;
            IsWriting = text.Length > 0;
        }

        public void SetStrength(float alpha)
        {
            Text.alpha = alpha;
        }

        /// <returns> The two sides with an arrow, and the condition above it </returns>
        public string Join(string reactants, string products, string condition)
        {
            if (condition.Length == 0) return $"{reactants}  {GetArrow(1)}  {products}";

            var em = Text.font.faceInfo.pointSize * Text.font.faceInfo.scale;
            var width = ConditionSize * GetWidth(condition) / em;
            var (dash, tip) = (GetWidth("\u2014") / em, GetWidth("\u2192") / em);
            var dashes = Mathf.Clamp(Mathf.CeilToInt((width + 0.3f - tip) / (dash - DashOverlap)) + 1, 1, MostDashes);
            var arrow = dashes * (dash - DashOverlap) + tip;
            var before = (arrow - width) / 2;
            return $"{reactants}  <space={Format(before)}><voffset=0.6em><size={100 * ConditionSize:0}%>{condition}</size></voffset>" +
                   $"<space={Format(-before - width)}>{GetArrow(dashes)}  {products}";
        }

        private static string GetArrow(int dashes)
        {
            var text = "";
            for (var i = 0; i < dashes; i++) text += $"\u2014<space={Format(-DashOverlap)}>";
            return text + "\u2192";
        }

        private static string Format(float em) => em.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture) + "em";

        // Of a text in the size of the font
        private float GetWidth(string text)
        {
            var size = Text.fontSize;
            var isAutomatic = Text.enableAutoSizing;
            Text.enableAutoSizing = false;
            //Note: ten times smaller, as all texts that are not on a canvas
            Text.fontSize = 10;
            var width = Text.GetPreferredValues(text, float.PositiveInfinity, float.PositiveInfinity).x;
            Text.fontSize = size;
            Text.enableAutoSizing = isAutomatic;
            return width * Text.font.faceInfo.pointSize * Text.font.faceInfo.scale;
        }

        private void Update()
        {
            if (!IsWriting) return;
            _letters += LettersPerSecond * Time.deltaTime;
            Text.maxVisibleCharacters = (int)_letters;
            if (_letters < Text.textInfo.characterCount) return;
            Text.maxVisibleCharacters = int.MaxValue;
            IsWriting = false;
        }
    }
}
