using com.ethnicthv.chemlab.client.api.core.game;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.core.game.hand
{
    /// <summary>
    /// Finds where the tool in the hand is: beside the view, or at what it is used on.
    /// </summary>
    public static class HandPlacement
    {
        private const float PourAngle = 100;
        private const float DipAngle = 72;
        private const float PourHeight = 0.6f;
        private const float DipDepth = 0.25f;
        private const float NearestDistance = 3;
        private const float WallPart = 0.75f;

        // What lies on the table, such as a spoon, is held so that its top can be seen. In degrees.
        private const float FlatPart = 0.5f;
        private const float FlatTilt = 25;

        /// <param name="eyes"> The camera of the player </param>
        /// <param name="bounds"> Of the tool, seen from its origin </param>
        /// <param name="freeDistance"> How far there is nothing in front of the player </param>
        public static Pose FindRest(Transform eyes, Bounds bounds, float freeDistance)
        {
            var yaw = Quaternion.Euler(0, eyes.eulerAngles.y, 0);
            var size = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
            var distance = Mathf.Max(NearestDistance, Mathf.Min(5.5f + 0.8f * size, WallPart * freeDistance));
            var middle = eyes.TransformPoint(new Vector3(0.36f * distance, -0.22f * distance, distance));
            var turn = bounds.size.y < FlatPart * bounds.size.z
                ? yaw * Quaternion.Euler(Mathf.DeltaAngle(0, eyes.eulerAngles.x) - FlatTilt, 0, 0)
                : yaw;
            return new Pose(middle - turn * bounds.center, turn);
        }

        /// <param name="yaw"> Where the player looks, in degrees </param>
        /// <param name="bounds"> Of the tool, seen from its origin </param>
        /// <param name="pose"> How it is held </param>
        /// <param name="point"> The top of what it is used on </param>
        public static Pose FindUse(float yaw, Bounds bounds, HandPose pose, Vector3 point)
        {
            var turn = Quaternion.Euler(0, yaw, 0);
            switch (pose)
            {
                case HandPose.Tilt:
                    turn *= Quaternion.Euler(0, 0, PourAngle);
                    var rim = new Vector3(bounds.min.x, bounds.max.y, bounds.center.z);
                    return new Pose(point + Vector3.up * PourHeight - turn * rim, turn);
                case HandPose.Dip:
                    turn *= Quaternion.Euler(DipAngle, 0, 0);
                    var tip = new Vector3(bounds.center.x, bounds.min.y, bounds.max.z);
                    return new Pose(point + Vector3.down * DipDepth - turn * tip, turn);
                default:
                    return new Pose(point, turn);
            }
        }

        public static Vector3 FindPoint(GameObject target, HandPose pose)
        {
            var place = target.GetComponentInParent<IUsePoint>();
            //Note: a flask in a stand is used at its own top
            var tool = target.GetComponentInParent<IInteractable>() as Component;
            var isInside = tool != null && place is Component owner && tool.transform != owner.transform &&
                           tool.transform.IsChildOf(owner.transform);
            return place == null || isInside ? ToolPlace.GetTop(target) : place.GetUsePoint(pose);
        }
    }
}
