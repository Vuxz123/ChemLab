using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.client.game.room;
using TMPro;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.ui.utility
{
    /// <summary>
    /// Searches the substances of the laboratory, and puts a jar of the chosen one on the counter.
    /// </summary>
    public class SubstancePanelController : UtilityPanelController
    {
        [SerializeField] private TMP_InputField searchInput;
        [SerializeField] private TextMeshProUGUI messageText;
        [SerializeField] private Transform itemContainer;
        [SerializeField] private SubstanceItemController itemPrefab;

        private readonly List<SubstanceItemController> _items = new();
        private SubstanceStore _store;
        private List<Substance> _substances;

        private void Awake()
        {
            searchInput.onValueChanged.AddListener(Search);
        }

        public void SetupPanel(SubstanceStore store)
        {
            _store = store;
        }

        public override void OpenPanel()
        {
            base.OpenPanel();
            _substances = _store.GetSubstances();
            searchInput.SetTextWithoutNotify("");
            Search("");
            searchInput.ActivateInputField();
        }

        private void Search(string text)
        {
            var found = SubstanceCatalog.Search(_substances, text);
            while (_items.Count < found.Count) _items.Add(Instantiate(itemPrefab, itemContainer));
            for (var i = 0; i < _items.Count; i++)
            {
                _items[i].gameObject.SetActive(i < found.Count);
                if (i < found.Count) _items[i].Setup(found[i], Choose);
            }

            messageText.text = found.Any() ? "Choose a substance to get a jar of it" : "Nothing found";
        }

        private void Choose(Substance substance)
        {
            if (_store.TryHandOut(substance)) ClosePanel();
            else messageText.text = "The counter is full, remove a jar first";
        }
    }
}
