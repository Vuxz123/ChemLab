using UnityEngine;

namespace com.ethnicthv.chemlab.client.core.game
{
    public static class PointerRaycast
    {
        /// <summary>
        /// Find what is under the pointer in the main camera.
        /// </summary>
        public static bool TryHit(out RaycastHit hit, int layerMask = Physics.DefaultRaycastLayers)
        {
            var ray = ClientManager.Instance.mainCamera.ScreenPointToRay(Input.mousePosition);
            return Physics.Raycast(ray, out hit, Mathf.Infinity, layerMask);
        }
    }
}
