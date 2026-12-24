using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.ui.utility
{
    /// <summary>
    /// A list that gets shorter while the player types. The enter key chooses the first result.
    /// </summary>
    public abstract class SearchPanelController<T> : UtilityPanelController
    {
        [SerializeField] private TMP_InputField searchInput;
        [SerializeField] private TextMeshProUGUI messageText;
        [SerializeField] private Transform itemContainer;
        [SerializeField] private SearchItemController itemPrefab;

        private readonly List<SearchItemController> _items = new();
        private List<T> _all;
        private List<T> _found;

        /// <summary> What the player should do </summary>
        protected abstract string Instruction { get; }

        protected virtual string EmptyMessage => "Nothing found";

        protected abstract List<T> GetAll();
        protected abstract List<T> Search(List<T> all, string text);
        protected abstract (string Title, string Detail) Describe(T item);
        protected abstract void Choose(T item);

        private void Awake()
        {
            searchInput.onValueChanged.AddListener(Show);
            searchInput.onSubmit.AddListener(_ =>
            {
                if (_found.Any()) Choose(_found[0]);
            });
        }

        public override void OpenPanel()
        {
            base.OpenPanel();
            _all = GetAll();
            searchInput.SetTextWithoutNotify("");
            Show("");
            searchInput.ActivateInputField();
        }

        /// <summary>
        /// Look again at what there is, with the same text.
        /// </summary>
        protected void Refresh()
        {
            _all = GetAll();
            Show(searchInput.text);
        }

        protected void Say(string message)
        {
            messageText.text = message;
        }

        private void Show(string text)
        {
            _found = Search(_all, text);
            while (_items.Count < _found.Count) _items.Add(Instantiate(itemPrefab, itemContainer));
            for (var i = 0; i < _items.Count; i++)
            {
                _items[i].gameObject.SetActive(i < _found.Count);
                if (i >= _found.Count) continue;
                var item = _found[i];
                var (title, detail) = Describe(item);
                _items[i].Setup(title, detail, () => Choose(item));
            }

            Say(_found.Any() ? Instruction : EmptyMessage);
        }
    }
}
