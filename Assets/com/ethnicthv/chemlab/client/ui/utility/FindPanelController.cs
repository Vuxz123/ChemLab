using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.client.game.find;
using com.ethnicthv.chemlab.client.game.room;

namespace com.ethnicthv.chemlab.client.ui.utility
{
    /// <summary>
    /// Searches everything in the laboratory, and lets the chosen thing glow.
    /// </summary>
    public class FindPanelController : SearchPanelController<FoundItem>
    {
        private LabFinder _finder;

        protected override string Instruction => "Choose what you want to find";

        public void OpenPanel(LabFinder finder)
        {
            _finder = finder;
            OpenPanel();
        }

        protected override List<FoundItem> GetAll() => _finder.GetItems();

        protected override List<FoundItem> Search(List<FoundItem> all, string text)
        {
            return NameSearch.Find(all, text, item => item.Name, item => item.Formula);
        }

        protected override (string Title, string Detail) Describe(FoundItem item)
        {
            var details = new[] { item.Formula, $"{item.Distance:0.0} m", item.Count > 1 ? $"{item.Count} of them" : null };
            return (item.Name, string.Join(", ", details.Where(detail => !string.IsNullOrEmpty(detail))));
        }

        protected override void Choose(FoundItem item)
        {
            _finder.Track(item);
            ClosePanel();
        }
    }
}
