using com.ethnicthv.chemlab.client.game;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.core.game.hand
{
    /// <summary>
    /// Finds where the eyes have to be to read the marks of a vessel: in front of them, as high as the liquid. From above or
    /// below, the liquid seems to stand at another mark.
    /// </summary>
    public static class LevelView
    {
        // From the glass
        private const float Distance = 2.4f;

        // The marks of a thin glass are narrow
        private const float ThinRadius = 0.2f;
        private const float ThinDistance = 1.3f;
        private const float NearestDistance = 1.2f;

        // Between the eyes and what is in the way
        private const float Gap = 0.3f;

        /// <param name="target"> What the player looks at </param>
        /// <returns> Null if it has no marks </returns>
        public static Vessel FindMarked(GameObject target)
        {
            var vessel = target == null ? null : target.GetComponentInParent<Vessel>();
            return vessel == null || vessel.Marks == null ? null : vessel;
        }

        /// <param name="vessel"> One with marks </param>
        /// <param name="eyes"> Where the player looks from </param>
        /// <returns> The side that the marks are read from, level </returns>
        public static Vector3 FindFront(Vessel vessel, Vector3 eyes)
        {
            var marks = Vector3.ProjectOnPlane(vessel.Marks.forward, Vector3.up).normalized;
            var player = Vector3.ProjectOnPlane(eyes - vessel.transform.position, Vector3.up);
            return MarkTurn.CanTurn(vessel) && player.sqrMagnitude > 0.01f ? player.normalized : marks;
        }

        /// <param name="vessel"> One with marks </param>
        /// <param name="front"> The side that they are read from </param>
        public static Pose Find(Vessel vessel, Vector3 front)
        {
            var surface = vessel.Surface;
            var level = Mathf.Clamp(vessel.transform.InverseTransformPoint(surface).y, vessel.Shape.Bottom, vessel.Shape.Top);
            var radius = vessel.Shape.GetSmallestRadius(level);
            var glass = surface + front * radius;
            var distance = radius < ThinRadius ? ThinDistance : Distance;
            return new Pose(glass + front * FindRoom(vessel, glass, front, distance), Quaternion.LookRotation(-front));
        }

        //Note: the player looks past what stands close to the vessel
        private static float FindRoom(Vessel vessel, Vector3 start, Vector3 direction, float distance)
        {
            var room = distance;
            foreach (var hit in Physics.RaycastAll(start, direction, distance + Gap))
                if (!hit.collider.transform.IsChildOf(vessel.transform)) room = Mathf.Min(room, hit.distance - Gap);
            return Mathf.Max(NearestDistance, room);
        }
    }
}
