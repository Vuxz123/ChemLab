using System.Collections.Generic;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.editor
{
    /// <summary>
    /// A small heap of powder with flat faces, one unit wide and high.
    /// </summary>
    public static class SolidHeap
    {
        private const int Sides = 9;
        private const int Seed = 7;
        private const float Roughness = 0.12f;

        private static readonly (float Radius, float Height)[] Rings = { (1, 0), (0.72f, 0.4f), (0.36f, 0.75f) };

        public static Mesh Create()
        {
            var random = new System.Random(Seed);
            var rings = new Vector3[Rings.Length, Sides];
            for (var ring = 0; ring < Rings.Length; ring++)
            for (var side = 0; side < Sides; side++)
            {
                var angle = 2 * Mathf.PI * (side + 0.5f * ring) / Sides;
                var radius = Rings[ring].Radius * (1 - Roughness * (float)random.NextDouble());
                rings[ring, side] = new Vector3(radius * Mathf.Cos(angle), Rings[ring].Height, radius * Mathf.Sin(angle));
            }

            var corners = new List<Vector3>();
            for (var side = 0; side < Sides; side++)
            {
                var next = (side + 1) % Sides;
                for (var ring = 0; ring < Rings.Length - 1; ring++)
                {
                    corners.AddRange(new[] { rings[ring, side], rings[ring + 1, side], rings[ring, next] });
                    corners.AddRange(new[] { rings[ring, next], rings[ring + 1, side], rings[ring + 1, next] });
                }

                corners.AddRange(new[] { rings[Rings.Length - 1, side], Vector3.up, rings[Rings.Length - 1, next] });
            }

            var triangles = new int[corners.Count];
            for (var i = 0; i < triangles.Length; i++) triangles[i] = i;
            var mesh = new Mesh { name = "SolidHeap" };
            mesh.SetVertices(corners);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            return mesh;
        }
    }
}
