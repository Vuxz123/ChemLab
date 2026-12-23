using UnityEngine;

namespace com.ethnicthv.chemlab.client.ui
{
    public static class PointerPosition
    {
        /// <summary>
        /// Where a point of the screen is on the canvas of this element, which stands in front of a camera.
        /// </summary>
        public static Vector3 OnCanvas(Component element, Vector3 screenPoint)
        {
            var canvas = element.GetComponentInParent<Canvas>(true).rootCanvas;
            screenPoint.z = canvas.planeDistance;
            return canvas.worldCamera.ScreenToWorldPoint(screenPoint);
        }
    }
}
