using UnityEngine;

namespace com.ethnicthv.chemlab.client.game.tool
{
    /// <summary>
    /// Draws a liquid that falls: out over a rim, then down.
    /// </summary>
    public static class Stream
    {
        private const int Points = 8;

        public static LineRenderer Create(Transform parent, Material material)
        {
            var line = new GameObject("Stream").AddComponent<LineRenderer>();
            line.transform.SetParent(parent, false);
            line.material = material;
            line.useWorldSpace = true;
            line.positionCount = Points;
            line.numCapVertices = 4;
            line.numCornerVertices = 2;
            return line;
        }

        public static void Show(LineRenderer line, Vector3 start, Vector3 end, Color color, float width)
        {
            line.enabled = true;
            line.material.color = color;
            line.widthMultiplier = width;
            for (var i = 0; i < Points; i++)
            {
                var part = i / (Points - 1f);
                //Note: it falls faster and faster, so most of the way to the side is at the top
                var side = Mathf.Sqrt(part);
                line.SetPosition(i, new Vector3(Mathf.Lerp(start.x, end.x, side), Mathf.Lerp(start.y, end.y, part),
                    Mathf.Lerp(start.z, end.z, side)));
            }
        }
    }
}
