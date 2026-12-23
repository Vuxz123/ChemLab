using UnityEngine;

namespace com.ethnicthv.chemlab.client.core.game
{
    /// <summary>
    /// Tools stand on the top of a table or a shelf, not on its sides.
    /// </summary>
    public static class DropSurface
    {
        private const float SmallestUp = 0.9f;

        public static bool IsSurface(RaycastHit hit, LayerMask layers)
        {
            return hit.collider != null && (layers & (1 << hit.collider.gameObject.layer)) != 0 && hit.normal.y > SmallestUp;
        }
    }
}
