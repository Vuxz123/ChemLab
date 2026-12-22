using TMPro;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.ui.menu.newreaction
{
    public class ProductItemController : MonoBehaviour
    {
        [SerializeField] private TMP_InputField reactantIdInput;
        [SerializeField] private TMP_InputField ratioInput;

        private void Awake()
        {
            ReactionItemInput.ClearUnknownIdOnSubmit(reactantIdInput);
            ReactionItemInput.ResetInvalidNumberOnSubmit(ratioInput);
        }

        public (string id, int ratio) GetProduct()
        {
            var id = reactantIdInput.text;
            var ratio = int.Parse(ratioInput.text);
            return (id, ratio);
        }
        
        public bool IsValid()
        {
            return ReactionItemInput.HasKnownId(reactantIdInput) &&
                   ReactionItemInput.HasNumber(ratioInput);
        }
    }
}
