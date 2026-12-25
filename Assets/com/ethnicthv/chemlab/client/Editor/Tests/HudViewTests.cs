using System.Globalization;
using System.Linq;
using com.ethnicthv.chemlab.client.ui.notebook;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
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

        [Test]
        public void Time_IsOrangeWhenFast()
        {
            var time = new TimeView(_root);
            time.Show("Day 1, 08:05", "Normal time", false);
            Assert.AreEqual("Day 1, 08:05", Text("time-now"));
            Assert.AreEqual("T", Text("time-key"));
            Assert.AreEqual("Normal time", Text("time-speed"));
            Assert.IsFalse(_root.Q("time").ClassListContains("hud__time--fast"));

            time.Show("Day 1, 08:06", "60 times faster", true);
            Assert.IsTrue(_root.Q("time").ClassListContains("hud__time--fast"));
            time.Show("Day 1, 08:07", "Normal time", false);
            Assert.IsFalse(_root.Q("time").ClassListContains("hud__time--fast"));
        }

        [Test]
        public void Toolbar_ShowsWhetherMotionIsOn([Values] bool isOn)
        {
            bool? changed = null;
            var isNowOn = isOn;
            var toolbar = new ToolbarView(_root, () => isNowOn, value => changed = value);
            Assert.AreEqual(isOn, _root.Q<Toggle>("motion").value);

            //Note: the settings changed it
            isNowOn = !isOn;
            toolbar.Refresh();
            Assert.AreEqual(!isOn, _root.Q<Toggle>("motion").value);
            Assert.IsNull(changed);
        }

        [Test]
        public void Toolbar_DoesNotTakeTheKeyboard([Values("laboratory-button", "menu-button", "motion")] string part)
        {
            //Note: the keys to walk would move a focus too, and enter would press the button
            Assert.IsFalse(_root.Q(part).focusable);
        }

        [Test]
        public void Toolbar_ShowsWhereThePlayerIs()
        {
            var toolbar = new ToolbarView(_root, () => true, _ => { });
            toolbar.SetMenuOpen(true);
            Assert.IsTrue(_root.Q("menu-button").ClassListContains("lab-tab--on"));
            Assert.IsFalse(_root.Q("laboratory-button").ClassListContains("lab-tab--on"));
            toolbar.SetMenuOpen(false);
            Assert.IsFalse(_root.Q("menu-button").ClassListContains("lab-tab--on"));
            Assert.IsTrue(_root.Q("laboratory-button").ClassListContains("lab-tab--on"));
        }

        [Test]
        public void Marker_WritesMetersWithAPoint()
        {
            var culture = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = new CultureInfo("vi-VN");
                new MarkerView(_root).Show(new Vector3(0.5f, 0.5f, 5), "<b>Acid</b>", 1.5f);
                Assert.AreEqual("<b>Acid</b>", Text("marker-title"));
                Assert.IsFalse(_root.Q<Label>("marker-title").enableRichText);
                Assert.AreEqual("1.5 m", Text("marker-distance"));
            }
            finally
            {
                CultureInfo.CurrentCulture = culture;
            }
        }

        [Test]
        public void Marker_PointsToTheThing()
        {
            var size = new Vector2(1920, 1080);
            var (arrow, text, angle) = MarkerView.Place(new Vector3(0.5f, 0.5f, 5), size);
            Assert.AreEqual(90, angle, 0.1f, "down, over the thing");
            Assert.AreEqual(960, arrow.x, 0.1f);
            Assert.Less(arrow.y, 540);
            Assert.Less(text.y, arrow.y);

            (arrow, text, angle) = MarkerView.Place(new Vector3(2, 0.5f, 5), size);
            Assert.AreEqual(0, angle, 0.1f, "right");
            Assert.AreEqual(1920 - 130, arrow.x, 0.1f);

            (arrow, text, angle) = MarkerView.Place(new Vector3(0.5f, 2, 5), size);
            Assert.AreEqual(-90, angle, 0.1f, "up");
            Assert.AreEqual(130, arrow.y, 0.1f);
            Assert.Greater(text.y, arrow.y, "there is no room above it");

            (arrow, _, _) = MarkerView.Place(new Vector3(0.6f, 0.5f, -1), size);
            Assert.AreEqual(130, arrow.x, 0.1f, "behind the player, at a side");
        }

        [Test]
        public void Marker_KeepsLongNamesOnTheScreen([Values(-2, 3)] float x)
        {
            var text = MarkerView.Place(new Vector3(x, 0.5f, 5), new Vector2(1920, 1080), 480).Text;
            Assert.GreaterOrEqual(text.x - 240, 0);
            Assert.LessOrEqual(text.x + 240, 1920);
        }

        [Test]
        public void Marker_CanBeHidden()
        {
            var marker = new MarkerView(_root);
            Assert.IsFalse(IsVisible("marker"));
            marker.Show(new Vector3(0.5f, 0.5f, 5), "Acid", 1);
            Assert.IsTrue(IsVisible("marker"));
            marker.Hide();
            Assert.IsFalse(IsVisible("marker"));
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
            return _root.Q("hints").Query<Label>(className: className).ToList().Where(IsVisible).Select(label => label.text).ToArray();
        }
    }
}
