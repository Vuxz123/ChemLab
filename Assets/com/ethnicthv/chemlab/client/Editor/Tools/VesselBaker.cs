using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.client.game;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.editor
{
    /// <summary>
    /// Measures the inside of a glass model that stands around the vertical axis.
    /// </summary>
    public static class VesselBaker
    {
        // Rings just below and above a vertex, because the wall can jump there.
        private const float RingGap = 0.001f;
        // A hole of a side arm looks like a wall that is far away.
        private const float FarthestWall = 1.4f;
        // The liquid stays a little away from the glass.
        private const float Shrinking = 0.985f;
        private const float AxisOffset = 0.0007f;
        private const float Tolerance = 0.0001f;

        /// <param name="bottom"> Where the inside ends, if the model is open there </param>
        public static VesselShape Bake(Vector3[] vertices, int[] triangles, float? bottom = null)
        {
            var size = vertices.Max(vertex => vertex.y) - vertices.Min(vertex => vertex.y);
            var floor = bottom ?? FindFloor(vertices, triangles);

            var heights = new List<float>();
            var radii = new List<float>();
            foreach (var height in FindHeights(vertices, floor, size))
            {
                var ring = MeasureRing(vertices, triangles, height);
                if (ring == null) continue;
                heights.Add(height);
                radii.AddRange(ring);
            }

            return new VesselShape(heights.ToArray(), radii.ToArray());
        }

        /// <summary>
        /// The first thing that is met on the way down along the axis.
        /// </summary>
        public static float FindFloor(Vector3[] vertices, int[] triangles)
        {
            float lowest = vertices.Min(vertex => vertex.y), highest = vertices.Max(vertex => vertex.y);
            var size = highest - lowest;
            var above = new Vector3(AxisOffset * size, highest + size, AxisOffset * size);
            if (!TryHit(vertices, triangles, above, Vector3.down, out var distance))
                throw new ArgumentException("The model has no floor on its axis");
            return above.y - distance;
        }

        private static IEnumerable<float> FindHeights(Vector3[] vertices, float floor, float size)
        {
            var gap = RingGap * size;
            var last = float.NegativeInfinity;
            foreach (var height in vertices.Select(vertex => vertex.y).Append(floor).OrderBy(y => y))
            {
                if (height < floor || height - last < 3 * gap) continue;
                last = height;
                if (height - gap > floor) yield return height - gap;
                yield return height + gap;
            }
        }

        private static float[] MeasureRing(Vector3[] vertices, int[] triangles, float height)
        {
            var ring = new float[VesselShape.Sides];
            var hits = new List<float>();
            for (var side = 0; side < ring.Length; side++)
            {
                var isHit = TryHit(vertices, triangles, Vector3.up * height, VesselShape.GetDirection(side), out ring[side]);
                if (isHit) hits.Add(ring[side]);
            }

            if (hits.Count <= ring.Length / 2) return null;
            hits.Sort();
            var middle = hits[hits.Count / 2];
            return ring.Select(radius => Shrinking * (radius > FarthestWall * middle ? middle : radius)).ToArray();
        }

        private static bool TryHit(Vector3[] vertices, int[] triangles, Vector3 start, Vector3 direction, out float distance)
        {
            distance = float.PositiveInfinity;
            for (var i = 0; i < triangles.Length; i += 3)
            {
                var corner = vertices[triangles[i]];
                var first = vertices[triangles[i + 1]] - corner;
                var second = vertices[triangles[i + 2]] - corner;
                var cross = Vector3.Cross(direction, second);
                var determinant = Vector3.Dot(first, cross);
                if (Mathf.Abs(determinant) < 1e-12f) continue;

                var toStart = start - corner;
                var u = Vector3.Dot(toStart, cross) / determinant;
                if (u < -Tolerance || u > 1 + Tolerance) continue;
                var otherCross = Vector3.Cross(toStart, first);
                var v = Vector3.Dot(direction, otherCross) / determinant;
                if (v < -Tolerance || u + v > 1 + Tolerance) continue;
                var hit = Vector3.Dot(second, otherCross) / determinant;
                if (hit > 0 && hit < distance) distance = hit;
            }

            return !float.IsInfinity(distance);
        }
    }
}
