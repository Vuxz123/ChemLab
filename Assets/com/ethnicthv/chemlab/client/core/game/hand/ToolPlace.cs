using UnityEngine;

namespace com.ethnicthv.chemlab.client.core.game.hand
{
    public static class ToolPlace
    {
        /// <summary> The middle of the top of what the player looks at </summary>
        public static Vector3 GetTop(GameObject target)
        {
            var bounds = target.GetComponent<Collider>().bounds;
            return new Vector3(bounds.center.x, bounds.max.y, bounds.center.z);
        }
    }
}
