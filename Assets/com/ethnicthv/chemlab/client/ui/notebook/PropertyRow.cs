using UnityEngine.UIElements;

namespace com.ethnicthv.chemlab.client.ui.notebook
{
    /// <summary>
    /// One property on a ruled line: its name, its value and its unit.
    /// </summary>
    [UxmlElement]
    public partial class PropertyRow : VisualElement
    {
        private readonly Label _label = new() { name = "label" };
        private readonly Label _value = new() { name = "value" };
        private readonly Label _unit = new() { name = "unit" };

        public PropertyRow()
        {
            AddToClassList("lab-property");
            _label.AddToClassList("lab-property__label");
            _value.AddToClassList("lab-property__value");
            _unit.AddToClassList("lab-property__unit");
            Add(_label);
            Add(_value);
            Add(_unit);
            Unit = null;
        }

        [UxmlAttribute]
        public string Label
        {
            get => _label.text;
            set => _label.text = value;
        }

        [UxmlAttribute]
        public string Value
        {
            get => _value.text;
            set => _value.text = value;
        }

        [UxmlAttribute]
        public string Unit
        {
            get => _unit.text;
            set => LabField.SetText(_unit, value);
        }
    }
}
