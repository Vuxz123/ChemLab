using System;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.game
{
    /// <summary>
    /// The inside of a glass: rings of radii around the vertical axis, from the bottom to the rim.
    /// Between two rings the wall is straight.
    /// </summary>
    [Serializable]
    public class VesselShape
    {
        public const int Sides = 16;

        private const int SearchSteps = 24;

        [SerializeField] private float[] heights;
        [SerializeField] private float[] radii;

        /// <param name="heights"> The height of each ring, from low to high </param>
        /// <param name="radii"> The radii of the first ring, then those of the second ring and so on </param>
        public VesselShape(float[] heights, float[] radii)
        {
            if (heights.Length < 2) throw new ArgumentException("A vessel needs at least two rings");
            if (radii.Length != heights.Length * Sides)
                throw new ArgumentException($"Every ring needs {Sides} radii");
            this.heights = heights;
            this.radii = radii;
        }

        public int Rings => heights.Length;
        public float Bottom => heights[0];
        public float Top => heights[^1];
        public float Volume => GetVolume(Top);

        public static Vector3 GetDirection(int side)
        {
            var angle = 2 * Mathf.PI * side / Sides;
            return new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
        }

        public float GetRingHeight(int ring)
        {
            return heights[ring];
        }

        public float GetRadius(float height, int side)
        {
            var ring = FindRing(height);
            return GetRadius(ring, GetPart(ring, height), side);
        }

        public float GetSmallestRadius(float height)
        {
            var smallest = float.PositiveInfinity;
            for (var side = 0; side < Sides; side++) smallest = Mathf.Min(smallest, GetRadius(height, side));
            return smallest;
        }

        /// <summary>
        /// The area of the inside at this height.
        /// </summary>
        public float GetArea(float height)
        {
            var ring = FindRing(height);
            return GetArea(ring, GetPart(ring, height));
        }

        /// <summary>
        /// The volume from the bottom up to the height.
        /// </summary>
        public float GetVolume(float height)
        {
            var volume = 0f;
            for (var ring = 0; ring < Rings - 1 && heights[ring] < height; ring++)
                volume += GetVolume(ring, GetPart(ring, height));
            return volume;
        }

        /// <summary>
        /// Find how high the liquid stands that takes this part of the volume.
        /// </summary>
        public float FindHeight(float partOfVolume)
        {
            var volume = Mathf.Clamp01(partOfVolume) * Volume;
            float low = Bottom, high = Top;
            for (var i = 0; i < SearchSteps; i++)
            {
                var middle = (low + high) / 2;
                if (GetVolume(middle) < volume) low = middle;
                else high = middle;
            }

            return (low + high) / 2;
        }

        private int FindRing(float height)
        {
            var ring = 0;
            while (ring < Rings - 2 && heights[ring + 1] < height) ring++;
            return ring;
        }

        private float GetPart(int ring, float height)
        {
            var size = heights[ring + 1] - heights[ring];
            return size <= 0 ? 0 : Mathf.Clamp01((height - heights[ring]) / size);
        }

        private float GetRadius(int ring, float part, int side)
        {
            return Mathf.Lerp(radii[ring * Sides + side], radii[(ring + 1) * Sides + side], part);
        }

        //Note: the area changes with the square of the height, so this rule is exact
        private float GetVolume(int ring, float part)
        {
            var height = (heights[ring + 1] - heights[ring]) * part;
            return height / 6 * (GetArea(ring, 0) + 4 * GetArea(ring, part / 2) + GetArea(ring, part));
        }

        private float GetArea(int ring, float part)
        {
            var sum = 0f;
            for (var side = 0; side < Sides; side++)
                sum += GetRadius(ring, part, side) * GetRadius(ring, part, (side + 1) % Sides);
            return sum * Mathf.Sin(2 * Mathf.PI / Sides) / 2;
        }
    }
}
