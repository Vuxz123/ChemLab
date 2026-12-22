using TMPro;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.ui.menu.newreaction
{
    public class ReactantItemController : MonoBehaviour
    {
        [SerializeField] private TMP_InputField reactantIdInput;
        [SerializeField] private TMP_InputField ratioInput;
        [SerializeField] private TMP_InputField orderInput;

        private void Awake()
        {
            ReactionItemInput.ClearUnknownIdOnSubmit(reactantIdInput);
            ReactionItemInput.ResetInvalidNumberOnSubmit(ratioInput);
            ReactionItemInput.ResetInvalidNumberOnSubmit(orderInput);
        }

        public (string id, int ratio, int order) GetReactant()
        {
            var id = reactantIdInput.text;
            var ratio = int.Parse(ratioInput.text);
            var order = int.Parse(orderInput.text);
            return (id, ratio, order);
        }
        
        public bool IsValid()
        {
            return ReactionItemInput.HasKnownId(reactantIdInput) &&
                   ReactionItemInput.HasNumber(ratioInput) &&
                   ReactionItemInput.HasNumber(orderInput);
        }
    }
}
