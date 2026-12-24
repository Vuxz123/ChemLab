using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.editor
{
    /// <summary>
    /// Finds what does not follow the style of the notebook interface, which docs/ui-style.md describes.
    /// </summary>
    public static class UiStyleRules
    {
        private static readonly Regex Comment = new(@"/\*.*?\*/", RegexOptions.Singleline);
        private static readonly Regex RawColor = new(@":[^;{}]*(#[0-9a-fA-F]{3,8}\b|\brgba?\s*\()");
        private static readonly Regex RawSize = new(@"font-size\s*:\s*[\d.]");
        private static readonly Regex InlineStyle = new(@"\sstyle\s*=\s*""");
        private static readonly Regex OldInterface = new(@"\bTMPro\b|\bUnityEngine\.UI\b");
        private static readonly Regex NewColor = new(@"\bnew\s+(UnityEngine\.)?Color(32)?\s*\(");
        private static readonly Regex Token = new(@"--([\w-]+)\s*:\s*(#[0-9a-fA-F]{6}(?:[0-9a-fA-F]{2})?)\s*;");

        public static IReadOnlyList<string> CheckUss(string text)
        {
            text = Comment.Replace(text, "");
            return Find(text, RawColor, "use a color token")
                .Concat(Find(text, RawSize, "use a size token")).ToList();
        }

        public static IReadOnlyList<string> CheckUxml(string text)
        {
            return Find(text, InlineStyle, "use a class instead of an inline style").ToList();
        }

        public static IReadOnlyList<string> CheckCode(string text)
        {
            return Find(text, OldInterface, "use UI Toolkit")
                .Concat(Find(text, NewColor, "use a class or a color token")).ToList();
        }

        /// <summary>
        /// The colors of the tokens, without the dashes in front of their names.
        /// </summary>
        public static IReadOnlyDictionary<string, Color> ReadColors(string tokensUss)
        {
            return Token.Matches(tokensUss).ToDictionary(match => match.Groups[1].Value, match =>
            {
                ColorUtility.TryParseHtmlString(match.Groups[2].Value, out var color);
                return color;
            });
        }

        /// <summary>
        /// The contrast ratio of WCAG 2, from 1 to 21.
        /// </summary>
        public static float Contrast(Color a, Color b)
        {
            var (light, dark) = (GetLuminance(a), GetLuminance(b));
            return (Mathf.Max(light, dark) + 0.05f) / (Mathf.Min(light, dark) + 0.05f);
        }

        private static float GetLuminance(Color color)
        {
            var linear = color.linear;
            return 0.2126f * linear.r + 0.7152f * linear.g + 0.0722f * linear.b;
        }

        private static IEnumerable<string> Find(string text, Regex rule, string advice)
        {
            return rule.Matches(text).Select(match => $"\"{match.Value.Trim()}\": {advice}");
        }
    }
}
