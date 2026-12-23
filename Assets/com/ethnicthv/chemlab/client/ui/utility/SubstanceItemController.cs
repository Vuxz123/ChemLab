using System;
using com.ethnicthv.chemlab.client.game.room;
using TMPro;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.ui.utility
{
    public class SubstanceItemController : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI nameText;

        private Substance _substance;
        private Action<Substance> _onChosen;

        public void Setup(Substance substance, Action<Substance> onChosen)
        {
            _substance = substance;
            _onChosen = onChosen;
            nameText.text = $"{substance.Name}  <alpha=#99>{(substance.IsSolution ? "in water" : substance.Formula)}";
        }

        public void OnClick()
        {
            _onChosen(_substance);
        }
    }
}
