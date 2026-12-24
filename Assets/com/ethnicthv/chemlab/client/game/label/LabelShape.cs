using System;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.game.label
{
    /// <summary>
    /// The form of a label that is bent around a surface: a grid of points, from the lower left to the upper right.
    /// </summary>
    [Serializable]
    public class LabelShape
    {
        public const int Columns = 12;
        public const int Rows = 4;
        public const int PointCount = (Columns + 1) * (Rows + 1);

        [SerializeField] private Vector2 size;
        [SerializeField] private Vector3[] points;

        /// <summary> The middle of the label. The letters are read along its z axis </summary>
        public Pose Pose { get; }

        public Vector2 Size => size;

        public LabelShape(Pose pose, Vector2 size, Vector3[] points)
        {
            if (points.Length != PointCount) throw new ArgumentException($"A label needs {PointCount} points");
            Pose = pose;
            this.size = size;
            this.points = points;
        }

        /// <returns> Where the point is on the flat label, from -0.5 to 0.5 </returns>
        public static Vector2 GetPlace(int point)
        {
            return new Vector2((float)(point % (Columns + 1)) / Columns - 0.5f, (float)(point / (Columns + 1)) / Rows - 0.5f);
        }

        /// <summary>
        /// Bend a point of the flat label.
        /// </summary>
        /// <param name="flat"> Its z is how far it is in front of the paper, below zero </param>
        public Vector3 Bend(Vector3 flat)
        {
            var column = Mathf.Clamp((flat.x / size.x + 0.5f) * Columns, 0, Columns);
            var row = Mathf.Clamp((flat.y / size.y + 0.5f) * Rows, 0, Rows);
            var (left, low) = (Mathf.Min((int)column, Columns - 1), Mathf.Min((int)row, Rows - 1));
            var (a, b) = (Get(left, low), Get(left + 1, low));
            var (c, d) = (Get(left, low + 1), Get(left + 1, low + 1));
            var point = Vector3.Lerp(Vector3.Lerp(a, b, column - left), Vector3.Lerp(c, d, column - left), row - low);
            return point + flat.z * Vector3.Cross(c - a, b - a).normalized * -1;
        }

        public Mesh CreatePaper()
        {
            var triangles = new int[2 * 6 * Columns * Rows];
            var next = 0;
            for (var row = 0; row < Rows; row++)
            for (var column = 0; column < Columns; column++)
            {
                var a = row * (Columns + 1) + column;
                var (b, c, d) = (a + 1, a + Columns + 1, a + Columns + 2);
                foreach (var corner in new[] { a, c, b, b, c, d }) triangles[next++] = corner;
                //Note: through glass, the back of the label can be seen too
                foreach (var corner in new[] { a, b, c, b, d, c }) triangles[next++] = PointCount + corner;
            }

            var vertices = new Vector3[2 * PointCount];
            points.CopyTo(vertices, 0);
            points.CopyTo(vertices, PointCount);
            var mesh = new Mesh { name = "Label", hideFlags = HideFlags.HideAndDontSave, vertices = vertices, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private Vector3 Get(int column, int row)
        {
            return points[row * (Columns + 1) + column];
        }
    }
}
