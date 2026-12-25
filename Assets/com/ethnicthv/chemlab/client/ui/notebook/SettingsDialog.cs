using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.client.core.game;
using UnityEngine;
using UnityEngine.UIElements;

namespace com.ethnicthv.chemlab.client.ui.notebook
{
    /// <summary>
    /// Everything that is chosen here is used at once.
    /// </summary>
    public class SettingsDialog : Dialog
    {
        private readonly IScreenModes _modes;
        private readonly Slider _volume;
        private readonly Slider _mouse;
        private readonly Toggle _motion;
        private readonly Toggle _fullScreen;
        private readonly DropdownField _size;

        protected override VisualElement First => _volume;

        public event Action Closed;

        public SettingsDialog(VisualElement root, ScreenStack stack, IScreenModes modes) : base(root, stack)
        {
            _modes = modes;
            _volume = root.Q<Slider>("volume");
            _volume.RegisterValueChangedCallback(change => GameSettings.Volume = change.newValue / 100);
            _mouse = root.Q<Slider>("mouse");
            (_mouse.lowValue, _mouse.highValue) = (100 * GameSettings.LeastSensitivity, 100 * GameSettings.MostSensitivity);
            _mouse.RegisterValueChangedCallback(change => GameSettings.MouseSensitivity = change.newValue / 100);
            foreach (var slider in new[] { _volume, _mouse })
                slider.RegisterValueChangedCallback(change => WriteValue(slider, change.newValue));
            _motion = root.Q<Toggle>("motion");
            _motion.RegisterValueChangedCallback(change => ViewMotion.IsOn = change.newValue);
            _fullScreen = root.Q<Toggle>("full-screen");
            _fullScreen.RegisterValueChangedCallback(_ => UseScreen());
            _size = root.Q<DropdownField>("size");
            _size.RegisterValueChangedCallback(_ => UseScreen());
            root.Q<Button>("reset-button").clicked += Reset;
        }

        public override void OpenPanel()
        {
            Read();
            base.OpenPanel();
        }

        public override void OnHidden()
        {
            PlayerPrefs.Save();
            Closed?.Invoke();
        }

        public void Reset()
        {
            GameSettings.Reset();
            Read();
        }

        private void Read()
        {
            _volume.SetValueWithoutNotify(100 * GameSettings.Volume);
            _mouse.SetValueWithoutNotify(100 * GameSettings.MouseSensitivity);
            WriteValue(_volume, _volume.value);
            WriteValue(_mouse, _mouse.value);
            _motion.SetValueWithoutNotify(ViewMotion.IsOn);
            _fullScreen.SetValueWithoutNotify(_modes.IsFullScreen);
            //Note: a window can have any size, also one that the monitor does not offer
            var sizes = new List<Vector2Int>(_modes.Sizes) { _modes.Size };
            _size.choices = sizes.Distinct().OrderBy(size => size.x).ThenBy(size => size.y).Select(UiText.ScreenSize).ToList();
            _size.SetValueWithoutNotify(UiText.ScreenSize(_modes.Size));
        }

        private void UseScreen()
        {
            var sizes = new List<Vector2Int>(_modes.Sizes) { _modes.Size };
            _modes.Use(sizes.First(size => UiText.ScreenSize(size) == _size.value), _fullScreen.value);
        }

        private static void WriteValue(Slider slider, float value)
        {
            slider.parent.Q<Label>(className: "settings__value").text = UiText.Percent(value);
        }
    }
}
