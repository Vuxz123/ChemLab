using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.client.ui.notebook;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace com.ethnicthv.chemlab.client.tests
{
    /// <summary>
    /// The menu with what can be done with a thing.
    /// </summary>
    public class OptionsMenuTests
    {
        private ScreenStack _stack;
        private VisualElement _root;
        private OptionsMenu _menu;

        [SetUp]
        public void SetUp()
        {
            _stack = new ScreenStack();
            _root = new VisualElement();
            _menu = new OptionsMenu(_root, _stack);
        }

        [Test]
        public void Menu_IsClosedAtFirst()
        {
            Assert.IsFalse(_menu.IsOpen);
            Assert.IsTrue(_root.style.display == DisplayStyle.None);
        }

        [Test]
        public void Choosing_ClosesFirst()
        {
            var wasOpen = true;
            Open(("Pour", () => wasOpen = _menu.IsOpen));
            Assert.IsTrue(_menu.IsOpen);

            _menu.Choose(0);
            Assert.IsFalse(wasOpen, "the action may open a dialog");
            Assert.IsFalse(_stack.IsViewOpen);
        }

        [Test]
        public void Setup_ReplacesTheOldOptions()
        {
            Open(("Pour", null), ("Name", null));
            Open(("<b>Empty</b>", null));
            var texts = _root.Query<Label>("text").ToList();
            CollectionAssert.AreEqual(new[] { "<b>Empty</b>" }, texts.Select(text => text.text));
            Assert.IsFalse(texts[0].enableRichText);
            Assert.DoesNotThrow(() => _menu.Choose(0));
        }

        [Test]
        public void Esc_ClosesIt()
        {
            Open(("Pour", null));
            Assert.IsTrue(_stack.TryCloseTop());
            Assert.IsFalse(_menu.IsOpen);
        }

        [Test]
        public void ClosePanel_WhenClosed_DoesNothing()
        {
            Assert.DoesNotThrow(_menu.ClosePanel);
        }

        [Test]
        public void Menu_StaysInsideTheScreen([Values(0, 960, 1920)] float x, [Values(0, 540, 1080)] float y)
        {
            var size = new Vector2(300, 400);
            var place = new Rect(OptionsMenu.FindPlace(new Vector2(x, y), size, new Vector2(1920, 1080)), size);
            Assert.GreaterOrEqual(place.xMin, 0);
            Assert.GreaterOrEqual(place.yMin, 0);
            Assert.LessOrEqual(place.xMax, 1920);
            Assert.LessOrEqual(place.yMax, 1080);
        }

        [Test]
        public void Menu_StartsUnderThePointer()
        {
            var point = new Vector2(960, 540);
            var place = new Rect(OptionsMenu.FindPlace(point, new Vector2(300, 200), new Vector2(1920, 1080)), new Vector2(300, 200));
            Assert.IsTrue(place.Contains(point));
        }

        private void Open(params (string, Action)[] options)
        {
            _menu.SetupOptions(new List<(string, Action)>(options), Vector2.zero);
            _menu.OpenPanel();
        }
    }
}
