using System.Linq;
using TMPro;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.core.renderer
{
    /// <summary>
    /// Makes the mesh of a short text, to draw it with the material of its font.
    /// </summary>
    public static class ChargeLabelMesh
    {
        private const float FontSize = 1.2f;

        /// <returns> A mesh facing back, with its middle at the origin </returns>
        public static Mesh Create(string text, TMP_FontAsset font)
        {
            var scale = FontSize / font.faceInfo.pointSize;
            var padding = (float)font.atlasPadding;
            var glyphs = text.Select(character => font.characterLookupTable[character].glyph).ToArray();
            var pen = -glyphs.Sum(glyph => glyph.metrics.horizontalAdvance) / 2;
            var middle = font.faceInfo.capLine / 2;

            var vertices = new Vector3[glyphs.Length * 4];
            var uvs = new Vector4[vertices.Length];
            var triangles = new int[glyphs.Length * 6];
            for (var i = 0; i < glyphs.Length; i++)
            {
                var metrics = glyphs[i].metrics;
                var rect = glyphs[i].glyphRect;
                for (var corner = 0; corner < 4; corner++)
                {
                    //Note: from the lower left one, clockwise
                    var right = corner >= 2 ? 1 : 0;
                    var top = corner is 1 or 2 ? 1 : 0;
                    vertices[i * 4 + corner] = scale * new Vector3(
                        pen + metrics.horizontalBearingX + right * metrics.width + (right * 2 - 1) * padding,
                        metrics.horizontalBearingY - (1 - top) * metrics.height + (top * 2 - 1) * padding - middle);
                    //Note: the font shader needs the scale to draw sharp edges, a negative one is bold
                    uvs[i * 4 + corner] = new Vector4(
                        (rect.x + right * rect.width + (right * 2 - 1) * padding) / font.atlasWidth,
                        (rect.y + top * rect.height + (top * 2 - 1) * padding) / font.atlasHeight, 0, -scale);
                }

                new[] { 0, 1, 2, 2, 3, 0 }.Select(corner => i * 4 + corner).ToArray().CopyTo(triangles, i * 6);
                pen += metrics.horizontalAdvance;
            }

            var mesh = new Mesh { name = text, hideFlags = HideFlags.HideAndDontSave };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetNormals(Enumerable.Repeat(Vector3.back, vertices.Length).ToArray());
            mesh.SetColors(Enumerable.Repeat(Color.black, vertices.Length).ToArray());
            mesh.SetTriangles(triangles, 0);
            return mesh;
        }
    }
}
