using System.Collections.Generic;
using com.ethnicthv.chemlab.client.game.room;

namespace com.ethnicthv.chemlab.client.ui.utility
{
    /// <summary>
    /// Searches the substances of the laboratory, and puts a jar of the chosen one on the counter.
    /// </summary>
    public class SubstancePanelController : SearchPanelController<Substance>
    {
        private SubstanceStore _store;

        protected override string Instruction => "Choose a substance to get a jar of it";

        public void SetupPanel(SubstanceStore store)
        {
            _store = store;
        }

        protected override List<Substance> GetAll() => _store.GetSubstances();
        protected override List<Substance> Search(List<Substance> all, string text) => SubstanceCatalog.Search(all, text);

        protected override (string Title, string Detail) Describe(Substance substance)
        {
            return (substance.Name, substance.IsSolution ? "in water" : substance.Formula);
        }

        protected override void Choose(Substance substance)
        {
            if (_store.TryHandOut(substance)) ClosePanel();
            else Say("The counter is full, remove a jar first");
        }
    }
}
