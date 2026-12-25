using System.Globalization;
using System.Linq;
using com.ethnicthv.chemlab.client.api.ui.element;
using com.ethnicthv.chemlab.engine.api;
using com.ethnicthv.chemlab.engine.api.element;
using UnityEngine.UIElements;

namespace com.ethnicthv.chemlab.client.ui.notebook
{
    /// <summary>
    /// Tells about an element, with a picture of its electrons.
    /// </summary>
    public class ElementWindow : Window, IElementPanelController
    {
        public ElementWindow(VisualElement root, ScreenStack stack) : base(root, stack) { }

        public void SetupPanel(Element element)
        {
            var property = ElementProperty.GetElementProperty(element);
            var shells = ElementUtil.AnalyzeElectronConfiguration(property.ElectronConfiguration);
            Root.Q<ElectronShells>().Show(shells.OrderBy(shell => shell.Key).Select(shell => shell.Value).ToList());
            Root.Q<Label>("nucleus").text = property.Symbol;
            SetTitle(property.Name);
            SetRow("symbol", property.Symbol);
            SetRow("number", property.AtomicNumber.ToString(CultureInfo.InvariantCulture));
            SetRow("mass", property.AtomicMass.ToString(CultureInfo.InvariantCulture));
            SetRow("electrons", property.ElectronConfiguration.Length == 0 ? UiText.NotAvailable : property.ElectronConfiguration);
            var valences = property.Valences.Where(valence => valence != 0)
                .Select(valence => valence.ToString(CultureInfo.InvariantCulture)).ToList();
            SetRow("valences", valences.Count == 0 ? UiText.NoValences : string.Join(", ", valences));
        }

        private void SetRow(string name, string value)
        {
            Root.Q<PropertyRow>(name).Value = value;
        }
    }
}
