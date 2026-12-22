using UnityEngine;

namespace com.ethnicthv.chemlab.client.ui.compound
{
    /// <summary>
    /// Moves the camera that shows a molecule. The camera turns around its box, which is at the center of the molecule.
    /// </summary>
    public static class MoleculeCamera
    {
        private const float UsualDistance = 20;
        private const float ClosestDistance = 5;
        private const float FarthestView = 100;

        // The bounds end at the centers of the atoms, so this leaves room for the atoms and a small border
        private const float Border = 1;

        /// <summary>
        /// Center a molecule, and move back if it is too large for the view. It stays in view however it is turned.
        /// </summary>
        public static void Frame(Transform cameraBox, (Vector3 Lowest, Vector3 Highest) bound)
        {
            cameraBox.position = (bound.Lowest + bound.Highest) / 2;

            var camera = cameraBox.GetComponentInChildren<Camera>(true);
            var radius = Vector3.Distance(bound.Lowest, bound.Highest) / 2 + Border;
            var halfHeight = camera.fieldOfView / 2 * Mathf.Deg2Rad;
            var halfWidth = Mathf.Atan(Mathf.Tan(halfHeight) * camera.aspect);
            var distance = Mathf.Max(UsualDistance, radius / Mathf.Sin(Mathf.Min(halfHeight, halfWidth)));

            camera.farClipPlane = Mathf.Max(FarthestView, distance + radius);
            SetDistance(camera, distance);
        }

        /// <param name="camera"> The camera to move </param>
        /// <param name="amount"> How much closer to move, negative to move back </param>
        public static void Zoom(Camera camera, float amount)
        {
            var distance = -camera.transform.localPosition.z - amount;
            SetDistance(camera, Mathf.Clamp(distance, ClosestDistance, camera.farClipPlane * 0.9f));
        }

        private static void SetDistance(Camera camera, float distance)
        {
            camera.transform.localPosition = new Vector3(0, 0, -distance);
        }
    }
}
