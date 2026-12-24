using System.Collections.Generic;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.game
{
    /// <summary>
    /// Builds the body of the liquid or the gas in a vessel: the wall up to the level, a flat surface and a floor.
    /// </summary>
    public static class LiquidMesh
    {
        private const int Sides = VesselShape.Sides;

        public static void Build(Mesh mesh, VesselShape shape, float level)
        {
            Build(mesh, shape, shape.Bottom, level);
        }

        public static void Build(Mesh mesh, VesselShape shape, float floor, float level)
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var triangles = new List<int>();

            AddWall(shape, floor, level, vertices, normals, triangles);
            AddDisc(shape, level, Vector3.up, vertices, normals, triangles);
            AddDisc(shape, floor, Vector3.down, vertices, normals, triangles);

            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
        }

        private static void AddWall(VesselShape shape, float floor, float level, List<Vector3> vertices,
            List<Vector3> normals, List<int> triangles)
        {
            var rings = 1;
            AddRing(shape, floor, vertices, normals);
            for (var ring = 0; ring < shape.Rings && shape.GetRingHeight(ring) < level; ring++)
            {
                if (shape.GetRingHeight(ring) <= floor) continue;
                AddRing(shape, shape.GetRingHeight(ring), vertices, normals);
                rings++;
            }

            AddRing(shape, level, vertices, normals);

            for (var ring = 0; ring < rings; ring++)
            for (var side = 0; side < Sides; side++)
            {
                var next = (side + 1) % Sides;
                int low = ring * Sides + side, lowNext = ring * Sides + next;
                triangles.AddRange(new[] { low, low + Sides, lowNext, lowNext, low + Sides, lowNext + Sides });
            }
        }

        private static void AddRing(VesselShape shape, float height, List<Vector3> vertices, List<Vector3> normals)
        {
            for (var side = 0; side < Sides; side++)
            {
                vertices.Add(GetPoint(shape, height, side));
                normals.Add(VesselShape.GetDirection(side));
            }
        }

        private static void AddDisc(VesselShape shape, float height, Vector3 normal, List<Vector3> vertices,
            List<Vector3> normals, List<int> triangles)
        {
            var center = vertices.Count;
            vertices.Add(Vector3.up * height);
            normals.Add(normal);
            for (var side = 0; side < Sides; side++)
            {
                vertices.Add(GetPoint(shape, height, side));
                normals.Add(normal);
                int current = center + 1 + side, next = center + 1 + (side + 1) % Sides;
                triangles.AddRange(normal.y > 0 ? new[] { center, next, current } : new[] { center, current, next });
            }
        }

        private static Vector3 GetPoint(VesselShape shape, float height, int side)
        {
            return VesselShape.GetDirection(side) * shape.GetRadius(height, side) + Vector3.up * height;
        }
    }
}
