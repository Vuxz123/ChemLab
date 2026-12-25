using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.assets.input;
using com.ethnicthv.chemlab.client.core.game;
using com.ethnicthv.chemlab.client.ui.notebook;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace com.ethnicthv.chemlab.client.tests
{
    /// <summary>
    /// The title, the pause menu and the settings.
    /// </summary>
    public class GameShellTests
    {
        private class Modes : IScreenModes
        {
            public bool IsFullScreen { get; private set; } = true;
            public Vector2Int Size { get; private set; } = new(1000, 700);
            public IReadOnlyList<Vector2Int> Sizes { get; } = new Vector2Int[] { new(1920, 1080), new(1280, 720) };
            public void Use(Vector2Int size, bool isFullScreen) => (Size, IsFullScreen) = (size, isFullScreen);
        }

        private static readonly string[] Keys = { "chemlab.volume", "chemlab.mouse-sensitivity", "chemlab.view-motion" };

        private readonly Dictionary<string, float?> _kept = new();
        private ScreenStack _stack;
        private GameShell _shell;
        private Modes _modes;
        private int _quits;
        private int _starts;

        [SetUp]
        public void SetUp()
        {
            //Note: these are the settings of the person who runs the tests
            foreach (var key in Keys)
                _kept[key] = !PlayerPrefs.HasKey(key) ? null : key == Keys[2] ? PlayerPrefs.GetInt(key) : PlayerPrefs.GetFloat(key);
            GameSettings.Reset();
            _stack = new ScreenStack();
            _modes = new Modes();
            (_quits, _starts) = (0, 0);
            var layer = new VisualElement();
            _shell = new GameShell(name =>
            {
                var root = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>($"Assets/com/ethnicthv/assets/ui-toolkit/Screens/{name}.uxml").Instantiate();
                layer.Add(root);
                return root;
            }, _stack, _modes, () => _starts++, () => _quits++);
        }

        [TearDown]
        public void TearDown()
        {
            GamePause.Set(false);
            ViewMotion.IsOn = _kept[Keys[2]] != 0;
            foreach (var (key, value) in _kept)
            {
                if (value == null) PlayerPrefs.DeleteKey(key);
                else if (key == Keys[2]) PlayerPrefs.SetInt(key, (int)value);
                else PlayerPrefs.SetFloat(key, value.Value);
            }

            GameSettings.Load();
        }

        private static void Click(IScreen screen, string button)
        {
            var clickable = screen.Root.Q<Button>(button).clickable;
            typeof(Clickable).GetMethod("Invoke", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Invoke(clickable, new object[] { null });
        }

        [Test]
        public void Back_PausesOnlyWhenNothingIsOpen()
        {
            _shell.GoBack();
            Assert.AreEqual(_shell.Pause, _stack.Top);
            Assert.AreEqual(0, Time.timeScale);
            Assert.IsTrue(AudioListener.pause);
            Click(_shell.Pause, "settings-button");
            Assert.AreEqual(_shell.Settings, _stack.Top);
            _shell.GoBack();
            Assert.AreEqual(_shell.Pause, _stack.Top);
            Assert.IsTrue(GamePause.IsPaused, "still in the pause menu");
            _shell.GoBack();
            Assert.IsFalse(_stack.IsViewOpen);
            Assert.AreEqual(1, Time.timeScale);
            Assert.IsFalse(AudioListener.pause);
        }

        [Test]
        public void Title_IsLeftOnlyThroughItsButton()
        {
            _stack.Open(_shell.Title);
            Assert.IsTrue(GamePause.IsPaused);
            _shell.GoBack();
            Assert.AreEqual(_shell.Title, _stack.Top, "the escape key");
            Click(_shell.Title, "controls-button");
            _shell.GoBack();
            Assert.AreEqual(_shell.Title, _stack.Top);
            Click(_shell.Title, "start-button");
            Assert.IsFalse(_stack.IsViewOpen);
            Assert.IsFalse(GamePause.IsPaused);
        }

        [Test]
        public void Quit_AsksOnlyWhenSomethingCanBeLost()
        {
            Click(_shell.Title, "quit-button");
            Assert.AreEqual(1, _quits);
            _shell.GoBack();
            Click(_shell.Pause, "quit-button");
            Assert.AreEqual(1, _quits);
            Assert.AreEqual(_shell.Confirm, _stack.Top);
            Click(_shell.Confirm, "cancel-button");
            Assert.AreEqual(1, _quits);
            Click(_shell.Pause, "quit-button");
            Click(_shell.Confirm, "confirm-button");
            Assert.AreEqual(2, _quits);
        }

        [Test]
        public void StartOver_AsksFirst()
        {
            _shell.GoBack();
            Click(_shell.Pause, "again-button");
            Assert.AreEqual(0, _starts);
            Click(_shell.Confirm, "confirm-button");
            Assert.AreEqual((1, 0), (_starts, _quits));
        }

        [Test]
        public void Settings_AreUsedAndKept()
        {
            _shell.Settings.OpenPanel();
            GameSettings.Volume = 0.25f;
            GameSettings.MouseSensitivity = 2;
            Assert.AreEqual(0.25f, AudioListener.volume);
            AudioListener.volume = 1;
            GameSettings.Load();
            Assert.AreEqual(0.25f, AudioListener.volume);
            Assert.AreEqual(2, GameSettings.MouseSensitivity);

            _shell.Settings.OpenPanel();
            Assert.AreEqual(25, _shell.Settings.Root.Q<Slider>("volume").value, 0.01f);
            CollectionAssert.AreEqual(new[] { "25 %", "200 %" }, _shell.Settings.Root.Query<Label>(className: "settings__value").ToList().Select(label => label.text));
            _shell.Settings.Reset();
            Assert.AreEqual((1f, 1f), (GameSettings.Volume, GameSettings.MouseSensitivity));
            Assert.AreEqual(100, _shell.Settings.Root.Q<Slider>("volume").value, 0.01f);
        }

        [TestCase(float.NaN, 1, 1)]
        [TestCase(-5, 0, 0.2f)]
        [TestCase(99, 1, 3)]
        public void Settings_ThatMakeNoSenseAreNotUsed(float kept, float volume, float sensitivity)
        {
            PlayerPrefs.SetFloat(Keys[0], kept);
            PlayerPrefs.SetFloat(Keys[1], kept);
            GameSettings.Load();
            Assert.AreEqual((volume, sensitivity), (GameSettings.Volume, GameSettings.MouseSensitivity));
        }

        [Test]
        public void ScreenSizes_IncludeTheOneOfTheWindow()
        {
            _shell.Settings.OpenPanel();
            var size = _shell.Settings.Root.Q<DropdownField>("size");
            CollectionAssert.AreEqual(new[] { "1000 x 700", "1280 x 720", "1920 x 1080" }, size.choices);
            Assert.AreEqual("1000 x 700", size.value);
            Assert.IsTrue(_shell.Settings.Root.Q<Toggle>("full-screen").value);
        }

        [Test]
        public void ScreenSize_CanGoBackToTheOneOfTheWindow()
        {
            _modes.Use(new Vector2Int(1000, 700), false);
            _shell.Settings.OpenPanel();
            ChooseSize("1920 x 1080");
            Assert.AreEqual(new Vector2Int(1920, 1080), _modes.Size);
            ChooseSize("1000 x 700");
            Assert.AreEqual(new Vector2Int(1000, 700), _modes.Size);
        }

        [Test]
        public void FullScreen_AfterTheWindowWasResizedTakesASizeOfTheMonitor()
        {
            _modes.Use(new Vector2Int(1000, 700), false);
            _shell.Settings.OpenPanel();
            _modes.Use(new Vector2Int(900, 500), false);
            _shell.Settings.Root.Q<Toggle>("full-screen").value = true;
            _shell.Settings.UseScreen();
            Assert.AreEqual((new Vector2Int(1920, 1080), true), (_modes.Size, _modes.IsFullScreen));
            Assert.AreEqual("1920 x 1080", _shell.Settings.Root.Q<DropdownField>("size").value);
        }

        //Note: without a panel, nothing tells the dialog about a new value
        private void ChooseSize(string size)
        {
            _shell.Settings.Root.Q<DropdownField>("size").value = size;
            _shell.Settings.UseScreen();
        }

        [Test]
        public void Controls_TellEveryActionOfTheInput()
        {
            var input = new GameInteract();
            var names = input.GameEnvironment.Get().actions.Select(action => action.name).ToList();
            //Note: it can only be disposed while the game runs
            UnityEngine.Object.DestroyImmediate(input.asset);
            CollectionAssert.AreEquivalent(names, ControlsDialog.Keys.Keys);
            Assert.AreEqual(ControlsDialog.Keys.Count, _shell.Controls.Root.Q("keys").childCount);
        }
    }
}
