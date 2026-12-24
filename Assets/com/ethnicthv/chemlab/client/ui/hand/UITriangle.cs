using UnityEngine;
using UnityEngine.UI;

namespace com.ethnicthv.chemlab.client.ui.hand
{
    /// <summary>
    /// A triangle that points to the right.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class UITriangle : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vertices)
        {
            vertices.Clear();
            var rect = GetPixelAdjustedRect();
            vertices.AddVert(new Vector3(rect.xMin, rect.yMin), color, Vector4.zero);
            vertices.AddVert(new Vector3(rect.xMin, rect.yMax), color, Vector4.zero);
            vertices.AddVert(new Vector3(rect.xMax, rect.center.y), color, Vector4.zero);
            vertices.AddTriangle(0, 1, 2);
        }
    }
}
