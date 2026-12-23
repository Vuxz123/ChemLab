using UnityEngine;

namespace com.ethnicthv.chemlab.client.core.game
{
    public static class PointerRaycast
    {
        // How far the player reaches, about three meters.
        private const float Reach = 45;

        /// <summary>
        /// Find what is under the pointer in the main camera, as far as the player reaches.
        /// </summary>
        public static bool TryHit(out RaycastHit hit, int layerMask = Physics.DefaultRaycastLayers)
        {
            return Physics.Raycast(GetRay(), out hit, Reach, layerMask);
        }

        public static Ray GetRay()
        {
            return ClientManager.Instance.mainCamera.ScreenPointToRay(Input.mousePosition);
        }
    }
}
