using com.ethnicthv.chemlab.client.core.game.hand;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.game.device
{
    /// <summary>
    /// Dries the wet solid on a dish while the lid is closed.
    /// </summary>
    public class Desiccator : MonoBehaviour
    {
        [SerializeField] private Door lid;
        [SerializeField] private ToolSlot slot;
        [Tooltip("In grams of water per second")]
        [SerializeField] private float speed = 0.1f;

        private void Update()
        {
            if (slot.IsFree || !lid.IsClosed) return;
            var dish = slot.Tool.GetComponentInChildren<SolidHolderBehaviour>();
            if (dish != null) dish.Dry(speed * Time.deltaTime);
        }
    }
}
