using System.Collections.Generic;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.game.effect
{
    /// <summary>
    /// Copies of meshes whose corners are not split, so that an outline around them has no gaps.
    /// </summary>
    public static class OutlineMesh
    {
        // Corners nearer than this are the same one, as a part of the size of the mesh
        private const float Rounding = 1e-4f;

        private static readonly Dictionary<Mesh, Mesh> Meshes = new();

        /// <param name="mesh"> A mesh that does not change </param>
        public static Mesh Get(Mesh mesh)
        {
            if (Meshes.TryGetValue(mesh, out var outline) && outline != null) return outline;
            return Meshes[mesh] = mesh.isReadable ? Create(mesh) : mesh;
        }

        public static Mesh Create(Mesh mesh)
        {
            var step = Mathf.Max(mesh.bounds.size.magnitude * Rounding, 1e-6f);
            var indices = new Dictionary<Vector3Int, int>();
            var vertices = new List<Vector3>();
            var corners = new List<int>();
            foreach (var vertex in mesh.vertices)
            {
                var place = Vector3Int.RoundToInt((vertex - mesh.bounds.center) / step);
                if (!indices.TryGetValue(place, out var index))
                {
                    indices[place] = index = vertices.Count;
                    vertices.Add(vertex);
                }

                corners.Add(index);
            }

            var triangles = new List<int>();
            for (var submesh = 0; submesh < mesh.subMeshCount; submesh++)
            {
                if (mesh.GetTopology(submesh) != MeshTopology.Triangles) continue;
                foreach (var corner in mesh.GetTriangles(submesh)) triangles.Add(corners[corner]);
            }

            var outline = new Mesh { name = mesh.name + " Outline", hideFlags = HideFlags.HideAndDontSave };
            outline.indexFormat = mesh.indexFormat;
            outline.SetVertices(vertices);
            outline.SetTriangles(triangles, 0);
            outline.RecalculateNormals();
            outline.RecalculateBounds();
            return outline;
        }
    }
}
