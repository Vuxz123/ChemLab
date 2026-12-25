using System;
using System.Collections.Generic;
using com.ethnicthv.chemlab.client.game.room;
using UnityEngine.UIElements;

namespace com.ethnicthv.chemlab.client.ui.notebook
{
    /// <summary>
    /// Searches the substances of the laboratory, and puts a jar of the chosen one on the counter.
    /// </summary>
    public class SubstanceDialog : SearchDialog<Substance>
    {
        private Func<List<Substance>> _getSubstances;
        private Func<Substance, bool> _tryHandOut;

        public SubstanceDialog(VisualElement root, ScreenStack stack)
            : base(root, stack, UiText.SubstancesTitle, UiText.ChooseSubstance) { }

        /// <param name="tryHandOut"> Puts a jar on the counter, false if there is no room </param>
        public void SetupPanel(Func<List<Substance>> getSubstances, Func<Substance, bool> tryHandOut)
        {
            _getSubstances = getSubstances;
            _tryHandOut = tryHandOut;
        }

        public void SetupPanel(SubstanceStore store) => SetupPanel(store.GetSubstances, store.TryHandOut);

        protected override List<Substance> GetAll() => _getSubstances();

        protected override List<Substance> Find(List<Substance> all, string text) => SubstanceCatalog.Search(all, text);

        protected override (string, string) Describe(Substance substance)
        {
            return (substance.Name, substance.IsSolution ? UiText.InWater : CompoundDetails.WriteFormula(substance.Molecule));
        }

        protected override void Choose(Substance substance)
        {
            if (_tryHandOut(substance)) ClosePanel();
            else Say(UiText.CounterIsFull, true);
        }
    }
}
