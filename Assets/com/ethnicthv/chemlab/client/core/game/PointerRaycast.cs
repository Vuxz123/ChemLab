using UnityEngine;

namespace com.ethnicthv.chemlab.client.core.game
{
    public static class PointerRaycast
    {
        // How far the player reaches, about two meters.
        public const float Reach = 32;

        private static readonly Vector3 Middle = new(0.5f, 0.5f);

        /// <summary>
        /// Find what is in the middle of the view, as far as the player reaches.
        /// </summary>
        public static bool TryHit(out RaycastHit hit, int layerMask = Physics.DefaultRaycastLayers)
        {
            return Physics.Raycast(GetRay(), out hit, Reach, layerMask);
        }

        public static Ray GetRay()
        {
            return ClientManager.Instance.mainCamera.ViewportPointToRay(Middle);
        }
    }
}
