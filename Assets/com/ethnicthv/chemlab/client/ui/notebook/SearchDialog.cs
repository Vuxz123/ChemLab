using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;

namespace com.ethnicthv.chemlab.client.ui.notebook
{
    /// <summary>
    /// A list that gets shorter while the player types. The enter key chooses the first result.
    /// </summary>
    public abstract class SearchDialog<T> : Dialog
    {
        private readonly string _instruction;
        private readonly LabField _search;
        private readonly Label _message;
        private readonly ListView _list;

        private List<T> _all = new();
        private List<T> _shown = new();

        public IReadOnlyList<T> Shown => _shown;

        protected override VisualElement First => _search;

        protected virtual string EmptyMessage => UiText.NothingFound;

        /// <param name="instruction"> What the player should do </param>
        protected SearchDialog(VisualElement root, ScreenStack stack, string title, string instruction) : base(root, stack)
        {
            _instruction = instruction;
            root.Q<Label>("title").text = title;
            _message = root.Q<Label>("message");
            _search = root.Q<LabField>("search");
            _search.Changed += Search;
            _search.Submitted += ChooseFirst;

            _list = root.Q<ListView>("list");
            _list.makeItem = MakeRow;
            _list.bindItem = (row, index) =>
            {
                var (text, detail) = Describe(_shown[index]);
                LabRow.Bind(row, text, detail);
                row.userData = index;
            };
            _list.itemsChosen += items =>
            {
                if (items.FirstOrDefault() is T item) Choose(item);
            };
        }

        protected abstract List<T> GetAll();
        protected abstract List<T> Find(List<T> all, string text);
        protected abstract (string Text, string Detail) Describe(T item);
        protected abstract void Choose(T item);

        public override void OpenPanel()
        {
            _search.Value = "";
            _all = GetAll();
            Search("");
            base.OpenPanel();
        }

        public void Search(string text)
        {
            ShowResults(text);
            if (_shown.Count > 0) _list.schedule.Execute(() => _list.ScrollToItem(0));
        }

        /// <summary>
        /// Look again at what there is, with the same text and at the same place of the list.
        /// </summary>
        public void Refresh()
        {
            _all = GetAll();
            ShowResults(_search.Value);
        }

        public void ChooseFirst()
        {
            if (_shown.Count > 0) Choose(_shown[0]);
        }

        /// <param name="isProblem"> Whether something did not work </param>
        protected void Say(string message, bool isProblem = false)
        {
            _message.text = message;
            _message.EnableInClassList("dialog__problem", isProblem);
        }

        private void ShowResults(string text)
        {
            _shown = Find(_all, text);
            _list.itemsSource = _shown;
            _list.RefreshItems();
            Say(_shown.Count > 0 ? _instruction : EmptyMessage);
        }

        private VisualElement MakeRow()
        {
            var row = LabRow.Make();
            row.RegisterCallback<ClickEvent>(_ =>
            {
                //Note: the list may have become shorter since it was shown
                if (row.userData is int index && index < _shown.Count) Choose(_shown[index]);
            });
            return row;
        }
    }
}
