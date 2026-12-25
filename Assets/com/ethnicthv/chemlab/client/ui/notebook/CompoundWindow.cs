using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using com.ethnicthv.chemlab.client.api.core;
using com.ethnicthv.chemlab.client.api.ui.compound;
using com.ethnicthv.chemlab.client.core.renderer;
using com.ethnicthv.chemlab.engine.api;
using com.ethnicthv.chemlab.engine.api.element;
using com.ethnicthv.chemlab.engine.api.molecule;
using com.ethnicthv.chemlab.engine.molecule;
using UnityEngine.UIElements;

namespace com.ethnicthv.chemlab.client.ui.notebook
{
    /// <summary>
    /// Shows a molecule, and which color stands for which element.
    /// </summary>
    public class CompoundWindow : Window, ICompoundPanelController
    {
        private readonly ITranslator _translator;
        private readonly Action<Element> _openElement;
        private readonly ScrollView _list;
        private readonly Dictionary<Element, VisualElement> _swatches = new();
        private IMolecule _molecule;

        public MoleculeView View { get; }

        /// <param name="openElement"> Tells more about an element that the player has chosen </param>
        public CompoundWindow(VisualElement root, ScreenStack stack, ITranslator translator, Action<Element> openElement)
            : base(root, stack)
        {
            _translator = translator;
            _openElement = openElement;
            _list = root.Q<ScrollView>("elements");
            View = root.Q<MoleculeView>();
            View.Framed += ShowColors;
        }

        public void SetDisplayedMolecule(IMolecule molecule)
        {
            //Note: it is not drawn again, so new rows would never get their colors
            if (_molecule == molecule) return;
            _molecule = molecule;
            SetTitle(CompoundDetails.WriteName(_translator, molecule));
            Root.Q<Label>("formula").text = molecule is Molecule known ? CompoundDetails.WriteFormula(known) : "";
            _list.Clear();
            _swatches.Clear();
            var elements = molecule.GetMolecularFormula().OrderBy(part => ElementProperty.GetElementProperty(part.Key).Name);
            foreach (var (element, count) in elements) _list.Add(MakeRow(element, count));
            if (IsOpen) View.Show(molecule.GetFormula());
        }

        public override void OnShown()
        {
            base.OnShown();
            if (_molecule != null) View.Show(_molecule.GetFormula());
        }

        public override void OnHidden()
        {
            View.ClearMolecule();
            base.OnHidden();
        }

        private VisualElement MakeRow(Element element, int count)
        {
            var row = LabRow.MakeChoice(ElementProperty.GetElementProperty(element).Name,
                count.ToString(CultureInfo.InvariantCulture), () => _openElement(element));
            var swatch = new VisualElement { pickingMode = PickingMode.Ignore };
            swatch.AddToClassList("compound-window__swatch");
            row.Insert(0, swatch);
            _swatches.Add(element, swatch);
            return row;
        }

        //Note: the renderer gives the colors when it draws the molecule
        private void ShowColors()
        {
            foreach (var (element, color) in RenderProgram.Instance.GetElementColors())
                if (_swatches.TryGetValue(element, out var swatch)) swatch.style.backgroundColor = color;
        }
    }
}
