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

        // The ones that can be chosen, in the same order
        private List<Vector2Int> _sizes = new();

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
            _sizes = _modes.Sizes.Append(_modes.Size).Distinct().OrderBy(size => size.x).ThenBy(size => size.y).ToList();
            _size.choices = _sizes.Select(UiText.ScreenSize).ToList();
            _size.SetValueWithoutNotify(UiText.ScreenSize(_modes.Size));
        }

        public void UseScreen()
        {
            //Note: the window can get another size while this is open, so only the list that is shown counts
            var size = _sizes[_size.index];
            if (_fullScreen.value && _modes.Sizes.Count > 0 && !_modes.Sizes.Contains(size))
            {
                size = _modes.Sizes.OrderBy(other => other.x * other.y).Last();
                _size.SetValueWithoutNotify(UiText.ScreenSize(size));
            }

            _modes.Use(size, _fullScreen.value);
        }

        private static void WriteValue(Slider slider, float value)
        {
            slider.parent.Q<Label>(className: "settings__value").text = UiText.Percent(value);
        }
    }
}
