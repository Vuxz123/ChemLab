using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace com.ethnicthv.chemlab.client.ui.notebook
{
    /// <summary>
    /// A line to write on, with its name above, its unit behind and what is wrong with it below.
    /// </summary>
    [UxmlElement]
    public partial class LabField : VisualElement
    {
        public const string ErrorClass = "lab-field--error";

        private readonly Label _label = new() { name = "label" };
        private readonly TextField _input = new() { name = "input" };
        private readonly Label _unit = new() { name = "unit" };
        private readonly Label _error = new() { name = "error" };

        /// <summary> The player has typed. A value set by code does not count </summary>
        public event Action<string> Changed;

        /// <summary> The enter key was pressed. Holding it does not count again </summary>
        public event Action Submitted;

        private bool _isEnterHeld;

        public LabField()
        {
            AddToClassList("lab-field");
            focusable = true;
            delegatesFocus = true;
            _label.AddToClassList("lab-field__label");
            _input.AddToClassList("lab-field__input");
            _unit.AddToClassList("lab-field__unit");
            _error.AddToClassList("lab-field__error");
            var line = new VisualElement();
            line.AddToClassList("lab-field__line");
            line.Add(_input);
            line.Add(_unit);
            Add(_label);
            Add(line);
            Add(_error);

            _input.RegisterValueChangedCallback(change =>
            {
                //Note: it was about the old text
                Error = null;
                Changed?.Invoke(change.newValue);
            });
            _input.RegisterCallback<KeyDownEvent>(OnKeyDown, TrickleDown.TrickleDown);
            _input.RegisterCallback<KeyUpEvent>(key =>
            {
                if (IsEnter(key.keyCode)) _isEnterHeld = false;
            }, TrickleDown.TrickleDown);
            //Note: the key may be released somewhere else
            _input.RegisterCallback<FocusOutEvent>(_ => _isEnterHeld = false);
            Label = Unit = null;
        }

        [UxmlAttribute]
        public string Label
        {
            get => _label.text;
            set => SetText(_label, value);
        }

        [UxmlAttribute]
        public string Unit
        {
            get => _unit.text;
            set => SetText(_unit, value);
        }

        [UxmlAttribute]
        public string Placeholder
        {
            get => _input.textEdition.placeholder;
            set => _input.textEdition.placeholder = value;
        }

        [UxmlAttribute]
        public string Value
        {
            get => _input.value;
            set => _input.SetValueWithoutNotify(value ?? "");
        }

        /// <summary> Null or empty if nothing is wrong </summary>
        [UxmlAttribute]
        public string Error
        {
            get => _error.text;
            set
            {
                SetText(_error, value);
                EnableInClassList(ErrorClass, !string.IsNullOrEmpty(value));
            }
        }

        private void OnKeyDown(KeyDownEvent key)
        {
            var isKey = IsEnter(key.keyCode);
            if (!isKey && key.character is not ('\n' or '\r')) return;
            //Note: the text field would leave its text, so that nothing can be typed anymore
            key.StopPropagation();
            if (!isKey || _isEnterHeld) return;
            _isEnterHeld = true;
            Submitted?.Invoke();
            if (!string.IsNullOrEmpty(Error)) _input.SelectAll();
        }

        private static bool IsEnter(KeyCode key) => key is KeyCode.Return or KeyCode.KeypadEnter;

        internal static void SetText(Label label, string text)
        {
            label.text = text ?? "";
            label.style.display = string.IsNullOrEmpty(text) ? DisplayStyle.None : DisplayStyle.Flex;
        }
    }
}
