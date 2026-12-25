using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;

namespace com.ethnicthv.chemlab.client.ui.notebook
{
    /// <summary>
    /// A page of the menu with a list, a search and the details of the chosen thing.
    /// </summary>
    public abstract class ListPage<T> : IScreen where T : class
    {
        // In milliseconds
        private const long ScrollDelay = 50;

        private readonly ListView _list;
        private readonly LabField _search;
        private readonly Label _emptyMessage;

        private IVisualElementScheduledItem _scrolling;
        private List<T> _all = new();
        private List<T> _shown = new();

        public VisualElement Root { get; }

        public IReadOnlyList<T> Shown => _shown;

        public T Selected { get; private set; }

        protected ListPage(VisualElement root)
        {
            Root = root;
            _emptyMessage = root.Q<Label>("empty-message");
            _emptyMessage.text = UiText.NothingFound;
            //Note: players name their own things
            root.Q<Label>("name").enableRichText = false;

            _search = root.Q<LabField>("search");
            _search.Changed += Search;
            _search.Submitted += () =>
            {
                if (_shown.Count > 0) Select(_shown[0]);
            };

            _list = root.Q<ListView>("list");
            _list.makeItem = LabRow.Make;
            _list.bindItem = (row, index) =>
            {
                var (text, detail) = Describe(_shown[index]);
                LabRow.Bind(row, text, detail);
            };
            _list.selectionChanged += chosen =>
            {
                if (chosen.FirstOrDefault() is T item) Select(item);
            };
            ShowList();
        }

        /// <summary> In the order of the list. Asked each time the page is shown </summary>
        protected abstract IEnumerable<T> GetAll();
        protected abstract List<T> Find(List<T> all, string text);
        protected abstract (string Text, string Detail) Describe(T item);
        protected abstract void ShowDetails(T item);

        public virtual void OnShown()
        {
            _all = GetAll().ToList();
            Search(_search.Value);
            if (Selected != null) ScrollTo(_shown.IndexOf(Selected));
            else if (_shown.Count > 0) Select(_shown[0]);
        }

        public virtual void OnHidden() { }

        public void Search(string text)
        {
            _shown = string.IsNullOrWhiteSpace(text) ? _all : Find(_all, text);
            ShowList();
            //Note: the best results are the first ones
            ScrollTo(0);
        }

        public void Select(T item)
        {
            if (Selected == item) return;
            Selected = item;
            ShowDetails(item);
            MarkSelected();
            ScrollTo(_shown.IndexOf(item));
        }

        protected void SetRow(string name, string value)
        {
            Root.Q<PropertyRow>(name).Value = value;
        }

        private void ShowList()
        {
            _list.itemsSource = _shown;
            _list.RefreshItems();
            _emptyMessage.style.display = _shown.Count == 0 ? DisplayStyle.Flex : DisplayStyle.None;
            MarkSelected();
        }

        private void MarkSelected()
        {
            var index = Selected == null ? -1 : _shown.IndexOf(Selected);
            _list.SetSelectionWithoutNotify(index < 0 ? Array.Empty<int>() : new[] { index });
        }

        private void ScrollTo(int index)
        {
            //Note: the list knows its size only after the next layout, and the last choice counts
            _scrolling?.Pause();
            if (index >= 0 && index < _shown.Count) _scrolling = _list.schedule.Execute(() => _list.ScrollToItem(index)).StartingIn(ScrollDelay);
        }
    }
}
