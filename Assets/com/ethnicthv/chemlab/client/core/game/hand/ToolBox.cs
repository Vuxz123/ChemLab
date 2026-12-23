using System.Linq;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.core.game.hand
{
    public static class ToolBox
    {
        /// <summary>
        /// The size of a tool with everything on it, seen from its own origin. Its colliders can be off.
        /// </summary>
        public static Bounds GetBounds(Transform tool)
        {
            var toTool = tool.worldToLocalMatrix;
            var corners = tool.GetComponentsInChildren<BoxCollider>().SelectMany(box => Enumerable.Range(0, 8).Select(corner =>
            {
                var side = new Vector3((corner & 1) - 0.5f, (corner >> 1 & 1) - 0.5f, (corner >> 2) - 0.5f);
                return (toTool * box.transform.localToWorldMatrix).MultiplyPoint3x4(box.center + Vector3.Scale(box.size, side));
            })).ToList();
            if (corners.Count == 0) return new Bounds();
            var bounds = new Bounds(corners[0], Vector3.zero);
            //Note: bounds are a struct, so a delegate would change a copy of them
            foreach (var corner in corners) bounds.Encapsulate(corner);
            return bounds;
        }
    }
}
