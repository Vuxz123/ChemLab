using System;
using System.Linq;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.core.game.hand
{
    /// <summary>
    /// Something with places for tools: look at any part of it to use the nearest one.
    /// </summary>
    public class SlotGroup : MonoBehaviour
    {
        [Tooltip("While it is closed, nothing can be put in or taken out. Optional")]
        [SerializeField] private MovingSurface cover;

        private bool _isClosed => cover != null && cover.IsClosed;

        public void Setup(MovingSurface newCover)
        {
            cover = newCover;
        }

        /// <returns> The nearest free slot that this tool fits in, null if there is none </returns>
        public ToolSlot FindFree(Transform tool, Vector3 point)
        {
            return _isClosed ? null : FindNearest(slot => slot.Fits(tool), point);
        }

        /// <returns> The nearest tool that stands in a slot, null if there is none </returns>
        public Transform FindTool(Vector3 point)
        {
            var slot = _isClosed ? null : FindNearest(slot => !slot.IsFree, point);
            return slot == null ? null : slot.Tool;
        }

        private ToolSlot FindNearest(Func<ToolSlot, bool> isWanted, Vector3 point)
        {
            return GetComponentsInChildren<ToolSlot>().Where(isWanted)
                .OrderBy(slot => (slot.transform.position - point).sqrMagnitude).FirstOrDefault();
        }
    }
}
