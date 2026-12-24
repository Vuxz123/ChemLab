using System.Linq;
using com.ethnicthv.chemlab.client.ui.notebook;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.UIElements;

namespace com.ethnicthv.chemlab.client.tests
{
    /// <summary>
    /// What the player sees while working in the laboratory.
    /// </summary>
    public class HudViewTests
    {
        private const string ScreenPath = "Assets/com/ethnicthv/assets/ui-toolkit/Screens/Hud.uxml";

        private VisualElement _root;
        private HudView _hud;

        [SetUp]
        public void SetUp()
        {
            _root = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(ScreenPath).CloneTree();
            _hud = new HudView(_root);
        }

        [Test]
        public void Tooltip_ShowsNameAndLabels()
        {
            Show("Beaker", null, "Waste\nHCl");
            Assert.IsTrue(IsVisible("tooltip"));
            Assert.AreEqual("Beaker", Text("tooltip-name"));
            Assert.AreEqual("Waste\nHCl", Text("tooltip-labels"));
        }

        [Test]
        public void Tooltip_IsHiddenWithoutTexts()
        {
            Show("Beaker", null, "Waste");
            Show(null, null, null);
            Assert.IsFalse(IsVisible("tooltip"));

            Show(null, null, "Waste");
            Assert.IsTrue(IsVisible("tooltip"));
            Assert.IsFalse(IsVisible("tooltip-name"));
        }

        [Test]
        public void Labels_AreNotRichText([Values("tooltip-name", "tooltip-labels")] string name)
        {
            Assert.IsFalse(_root.Q<Label>(name).enableRichText);
        }

        [Test]
        public void Hints_AreShownInOrder()
        {
            Show("Beaker", null, null, new KeyHint("Left", "Take"), new KeyHint("F", "More"));
            CollectionAssert.AreEqual(new[] { "Left", "F" }, VisibleTexts("lab-key"));
            CollectionAssert.AreEqual(new[] { "Take", "More" }, VisibleTexts("hud__action"));

            Show("Beaker", null, null, new KeyHint("Q", "Find"));
            CollectionAssert.AreEqual(new[] { "Q" }, VisibleTexts("lab-key"));
            CollectionAssert.AreEqual(new[] { "Find" }, VisibleTexts("hud__action"));
        }

        [Test]
        public void Message_IsHiddenWhenThereIsNone()
        {
            Show(null, "No room here", null);
            Assert.IsTrue(IsVisible("message"));
            Assert.AreEqual("No room here", Text("message"));

            Show(null, null, null);
            Assert.IsFalse(IsVisible("message"));
        }

        [Test]
        public void Point_ChangesItsClass()
        {
            var point = _root.Q("point");
            _hud.Point(true);
            Assert.IsTrue(point.ClassListContains("hud__point--on"));
            _hud.Point(false);
            Assert.IsFalse(point.ClassListContains("hud__point--on"));
        }

        [Test]
        public void Hide_HidesEverythingUntilTheNextShow()
        {
            Show("Beaker", null, null);
            Assert.IsTrue(IsVisible("hand"));
            _hud.Hide();
            Assert.IsFalse(IsVisible("hand"));
            Show("Beaker", null, null);
            Assert.IsTrue(IsVisible("hand"));
        }

        [Test]
        public void Hud_DoesNotTakeClicks()
        {
            Show("Beaker", "No room here", "Waste", new KeyHint("Left", "Take"));
            foreach (var element in _root.Q("hand").Query().ToList())
                Assert.AreEqual(PickingMode.Ignore, element.pickingMode, element.name);
        }

        private void Show(string target, string message, string labels, params KeyHint[] hints)
        {
            _hud.Show(target, hints, message, labels);
        }

        private string Text(string name) => _root.Q<Label>(name).text;

        private bool IsVisible(string name) => IsVisible(_root.Q(name));

        private static bool IsVisible(VisualElement element)
        {
            for (; element != null; element = element.parent)
                if (element.style.display == DisplayStyle.None) return false;
            return true;
        }

        private string[] VisibleTexts(string className)
        {
            return _root.Query<Label>(className: className).ToList().Where(IsVisible).Select(label => label.text).ToArray();
        }
    }
}
