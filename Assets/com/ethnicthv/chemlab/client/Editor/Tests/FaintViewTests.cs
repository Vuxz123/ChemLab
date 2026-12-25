using com.ethnicthv.chemlab.client.core.game;
using com.ethnicthv.chemlab.client.ui.notebook;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace com.ethnicthv.chemlab.client.tests
{
    public class FaintViewTests
    {
        private const string Key = "chemlab.view-motion";
        private const string Dialogs = "Assets/com/ethnicthv/assets/ui-toolkit/Screens/ConfirmDialog.uxml";

        private ScreenStack _stack;
        private VisualElement _shade;
        private FaintView _view;
        private float _blur;
        private int? _kept;

        [SetUp]
        public void SetUp()
        {
            //Note: it is the setting of the person who runs the tests
            _kept = PlayerPrefs.HasKey(Key) ? PlayerPrefs.GetInt(Key) : null;
            ViewMotion.IsOn = true;
            (_stack, _shade, _blur) = (new ScreenStack(), new VisualElement(), -1);
            _view = new FaintView(_shade, AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(Dialogs).Instantiate(), _stack, blur => _blur = blur);
        }

        [TearDown]
        public void TearDown()
        {
            ViewMotion.IsOn = _kept != 0;
            if (_kept == null) PlayerPrefs.DeleteKey(Key);
        }

        [TestCase(0, 0)]
        [TestCase(0.5f, 0.5f)]
        [TestCase(1, 1)]
        [TestCase(-1, 0)]
        [TestCase(3, 1)]
        [TestCase(float.NaN, 0)]
        public void Blur_StaysBetweenClearAndDark(float strength, float expected)
        {
            _view.SetBlur(strength);
            Assert.AreEqual(expected, _shade.style.opacity.value, 1e-5f);
            Assert.AreEqual(expected, _blur, 1e-5f);
            Assert.IsFalse(_stack.IsViewOpen, "the player can still walk away");
        }

        [Test]
        public void Shade_LetsClicksThrough()
        {
            Assert.AreEqual(PickingMode.Ignore, _shade.pickingMode);
        }

        [Test]
        public void WithoutMotion_ItOnlyGetsDark()
        {
            ViewMotion.IsOn = false;
            _view.SetBlur(0.5f);
            Assert.AreEqual(0.5f, _shade.style.opacity.value, 1e-5f);
            Assert.AreEqual(0, _blur);
        }

        [Test]
        public void WakingUp_ClearsTheViewAndTellsWhy()
        {
            _view.SetBlur(1);
            _view.WakeUp("You fainted", "There was chlorine in the air", null);
            Assert.AreEqual(0, _shade.style.opacity.value);
            Assert.AreEqual(0, _blur);
            Assert.AreEqual(_view, _stack.Top);
            Assert.AreEqual("You fainted", _view.Root.Q<Label>("title").text);
            Assert.AreEqual("There was chlorine in the air", _view.Root.Q<Label>("text").text);
            Assert.AreEqual(1, _view.Root.Query<Button>().ToList().Count);
        }

        [Test]
        public void WakingUp_ClosesWhatWasOpen()
        {
            var other = new ConfirmDialog(AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(Dialogs).Instantiate(), _stack);
            other.Ask("", "", "", null);
            _view.WakeUp("", "", null);
            _stack.TryCloseTop();
            Assert.IsFalse(_stack.IsViewOpen);
        }

        [Test]
        public void Closing_GoesOnOnce()
        {
            var count = 0;
            _view.WakeUp("", "", () => count++);
            Assert.AreEqual(0, count);
            Assert.IsTrue(_stack.TryCloseTop());
            Assert.AreEqual(1, count);
            _view.WakeUp("", "", null);
            _view.ClosePanel();
            Assert.AreEqual(1, count);
        }

        [Test]
        public void Closing_CanWakeUpAgain()
        {
            _view.WakeUp("first", "", () => _view.WakeUp("second", "", null));
            _view.ClosePanel();
            Assert.AreEqual("second", _view.Root.Q<Label>("title").text);
            Assert.AreEqual(_view, _stack.Top);
        }
    }
}
