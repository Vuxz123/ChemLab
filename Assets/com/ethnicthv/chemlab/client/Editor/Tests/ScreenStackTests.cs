using com.ethnicthv.chemlab.client.ui.notebook;
using NUnit.Framework;
using UnityEngine.UIElements;

namespace com.ethnicthv.chemlab.client.tests
{
    /// <summary>
    /// The player closes the screens of the notebook interface one after another, the uppermost first.
    /// </summary>
    public class ScreenStackTests
    {
        private class FakeScreen : IScreen
        {
            public VisualElement Root { get; } = new();
            public int TimesShown;
            public int TimesHidden;
            public void OnShown() => TimesShown++;
            public void OnHidden() => TimesHidden++;
            public bool IsVisible => Root.style.display != DisplayStyle.None;
        }

        private readonly ScreenStack _stack = new();
        private readonly FakeScreen _a = new();
        private readonly FakeScreen _b = new();
        private readonly FakeScreen _c = new();

        [TearDown]
        public void TearDown()
        {
            _stack.CloseAll();
            foreach (var screen in new[] { _a, _b, _c }) screen.TimesShown = screen.TimesHidden = 0;
        }

        [Test]
        public void TryCloseTop_WithoutAScreen_ReturnsFalse()
        {
            Assert.IsFalse(_stack.TryCloseTop());
            Assert.IsFalse(_stack.IsViewOpen);
        }

        [Test]
        public void TryCloseTop_ClosesTheLastOpenedFirst()
        {
            _stack.Open(_a);
            _stack.Open(_b);

            Assert.IsTrue(_stack.TryCloseTop());
            Assert.AreSame(_a, _stack.Top);
            Assert.IsTrue(_a.IsVisible);
            Assert.IsFalse(_b.IsVisible);
            Assert.AreEqual(1, _b.TimesHidden);
        }

        [Test]
        public void Open_Twice_BringsItToTheTop()
        {
            _stack.Open(_a);
            _stack.Open(_b);
            _stack.Open(_a);

            Assert.AreSame(_a, _stack.Top);
            Assert.IsTrue(_stack.TryCloseTop());
            Assert.IsTrue(_stack.TryCloseTop());
            Assert.IsFalse(_stack.IsViewOpen);
        }

        [Test]
        public void Close_InTheMiddle_KeepsTheOthers()
        {
            _stack.Open(_a);
            _stack.Open(_b);
            _stack.Open(_c);
            _stack.Close(_b);

            Assert.AreSame(_c, _stack.Top);
            Assert.AreEqual(1, _c.TimesShown);
            _stack.TryCloseTop();
            Assert.AreSame(_a, _stack.Top);
        }

        [Test]
        public void CoveredScreen_IsShownAgain()
        {
            _stack.Open(_a);
            _stack.Open(_b);
            Assert.AreEqual(0, _a.TimesHidden, "it is only covered");

            _stack.Close(_b);
            Assert.AreEqual(2, _a.TimesShown);
        }
    }
}
