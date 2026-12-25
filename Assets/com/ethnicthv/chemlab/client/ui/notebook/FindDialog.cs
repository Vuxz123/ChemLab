using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using com.ethnicthv.chemlab.client.game.find;
using com.ethnicthv.chemlab.client.game.room;
using UnityEngine.UIElements;

namespace com.ethnicthv.chemlab.client.ui.notebook
{
    /// <summary>
    /// Searches everything in the laboratory, and lets the chosen thing glow.
    /// </summary>
    public class FindDialog : SearchDialog<FoundItem>
    {
        private Func<List<FoundItem>> _getItems;
        private Action<FoundItem> _track;

        public FindDialog(VisualElement root, ScreenStack stack) : base(root, stack, UiText.FindTitle, UiText.ChooseThing) { }

        public void OpenPanel(Func<List<FoundItem>> getItems, Action<FoundItem> track)
        {
            _getItems = getItems;
            _track = track;
            OpenPanel();
        }

        public void OpenPanel(LabFinder finder) => OpenPanel(finder.GetItems, finder.Track);

        protected override List<FoundItem> GetAll() => _getItems();

        protected override List<FoundItem> Find(List<FoundItem> all, string text)
        {
            return NameSearch.Find(all, text, item => item.Name, item => item.Formula);
        }

        protected override (string, string) Describe(FoundItem item)
        {
            var distance = item.Distance.ToString("0.0", CultureInfo.InvariantCulture) + " m";
            var details = new[] { item.Formula, distance, item.Count > 1 ? UiText.Several(item.Count) : null };
            return (item.Name, string.Join(", ", details.Where(detail => !string.IsNullOrEmpty(detail))));
        }

        protected override void Choose(FoundItem item)
        {
            ClosePanel();
            _track(item);
        }
    }
}
