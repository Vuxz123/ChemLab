using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using com.ethnicthv.chemlab.client.editor;
using NUnit.Framework;

namespace com.ethnicthv.chemlab.client.tests
{
    /// <summary>
    /// The notebook interface takes its colors and sizes from one file, and can be read.
    /// </summary>
    public class UiStyleTests
    {
        private const string Assets = "Assets/com/ethnicthv/assets/ui-toolkit";
        private const string Code = "Assets/com/ethnicthv/chemlab/client/ui/notebook";
        private const string Guide = "docs/ui-style.md";
        private const string Tokens = Assets + "/Theme/tokens.uss";

        [TestCase(".a { color: #FFF; }")]
        [TestCase(".a { background-color: rgb(1, 2, 3); }")]
        [TestCase(".a { font-size: 20px; }")]
        public void CheckUss_FindsRawValues(string uss)
        {
            Assert.AreEqual(1, UiStyleRules.CheckUss(uss).Count);
        }

        [Test]
        public void CheckUss_AllowsTokens()
        {
            Assert.IsEmpty(UiStyleRules.CheckUss(".a { color: var(--ink); font-size: var(--size-body); /* #FFF */ }"));
        }

        [Test]
        public void CheckUxml_FindsInlineStyle()
        {
            Assert.AreEqual(1, UiStyleRules.CheckUxml("<ui:Label style=\"color: red\" />").Count);
        }

        [TestCase("using TMPro;")]
        [TestCase("using UnityEngine.UI;")]
        [TestCase("var c = new Color(1, 0, 0);")]
        public void CheckCode_FindsForbiddenCode(string code)
        {
            Assert.AreEqual(1, UiStyleRules.CheckCode(code).Count);
        }

        [Test]
        public void CheckCode_AllowsUiToolkit()
        {
            Assert.IsEmpty(UiStyleRules.CheckCode("using UnityEngine.UIElements;"));
        }

        [Test]
        public void Tokens_AreReadable(
            [Values("ink", "ink-soft", "accent", "danger")] string text,
            [Values("paper", "paper-raised", "paper-shade")] string background)
        {
            AssertReadable(text, background);
        }

        [Test]
        public void HudTokens_AreReadable([Values("hud-ink", "hud-key", "hud-fast")] string text)
        {
            AssertReadable(text, "ink");
        }

        [Test]
        public void SelectedText_CanBeSeen()
        {
            //Note: the selection is drawn over the text
            Assert.Less(UiStyleRules.ReadColors(File.ReadAllText(Tokens))["selection"].a, 0.5f);
        }

        [Test]
        public void ButtonTokens_AreReadable([Values("accent", "danger")] string background)
        {
            AssertReadable("paper-raised", background);
        }

        [Test]
        public void Project_FollowsTheRules()
        {
            var violations = Find(Assets, "*.uss").Where(path => path != Tokens).SelectMany(path => Check(path, UiStyleRules.CheckUss))
                .Concat(Find(Assets, "*.uxml").SelectMany(path => Check(path, UiStyleRules.CheckUxml)))
                .Concat(Find(Code, "*.cs").SelectMany(path => Check(path, UiStyleRules.CheckCode)));
            Assert.IsEmpty(string.Join("\n", violations));
        }

        [Test]
        public void Guide_NamesEveryTokenAndComponent()
        {
            Assert.IsTrue(File.Exists(Guide), Guide);
            var guide = File.ReadAllText(Guide);
            var tokens = Regex.Matches(File.ReadAllText(Tokens), @"^\s*(--[\w-]+)\s*:", RegexOptions.Multiline)
                .Select(match => match.Groups[1].Value);
            var components = Regex.Matches(File.ReadAllText(Assets + "/Theme/components.uss"), @"\.(lab-[a-z]+)\b")
                .Select(match => match.Groups[1].Value);
            Assert.IsEmpty(string.Join(", ", tokens.Concat(components).Distinct().Where(name => !guide.Contains(name))));
        }

        private static void AssertReadable(string text, string background)
        {
            var colors = UiStyleRules.ReadColors(File.ReadAllText(Tokens));
            Assert.GreaterOrEqual(UiStyleRules.Contrast(colors[text], colors[background]), 4.5f);
        }

        private static IEnumerable<string> Find(string folder, string pattern)
        {
            return Directory.Exists(folder)
                ? Directory.GetFiles(folder, pattern, SearchOption.AllDirectories).Select(path => path.Replace('\\', '/'))
                : Enumerable.Empty<string>();
        }

        private static IEnumerable<string> Check(string path, System.Func<string, IReadOnlyList<string>> check)
        {
            return check(File.ReadAllText(path)).Select(message => $"{path}: {message}");
        }
    }
}
