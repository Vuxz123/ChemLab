using System;
using TMPro;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.ui.utility
{
    /// <summary>
    /// One result of a search.
    /// </summary>
    public class SearchItemController : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI nameText;

        private Action _onChosen;

        public void Setup(string title, string detail, Action onChosen)
        {
            _onChosen = onChosen;
            nameText.text = $"{title}  <alpha=#99>{detail}";
        }

        public void OnClick()
        {
            _onChosen();
        }
    }
}
