using TMPro;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.ui.menu.newreaction
{
    public class CatalystItemController : MonoBehaviour
    {
        [SerializeField] private TMP_InputField reactantIdInput;
        [SerializeField] private TMP_InputField orderInput;

        private void Awake()
        {
            ReactionItemInput.ClearUnknownIdOnSubmit(reactantIdInput);
            ReactionItemInput.ResetInvalidNumberOnSubmit(orderInput);
        }

        public (string id, int order) GetCatalyst()
        {
            var id = reactantIdInput.text;
            var order = int.Parse(orderInput.text);
            return (id, order);
        }
        
        public bool IsValid()
        {
            return ReactionItemInput.HasKnownId(reactantIdInput) &&
                   ReactionItemInput.HasNumber(orderInput);
        }
    }
}
