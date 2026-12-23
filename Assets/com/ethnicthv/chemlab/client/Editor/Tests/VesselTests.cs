using System.Linq;
using com.ethnicthv.chemlab.client.editor;
using com.ethnicthv.chemlab.client.game;
using NUnit.Framework;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.tests
{
    public class VesselTests
    {
        private static VesselShape Create(params (float Height, float Radius)[] rings)
        {
            return new VesselShape(rings.Select(ring => ring.Height).ToArray(),
                rings.SelectMany(ring => Enumerable.Repeat(ring.Radius, VesselShape.Sides)).ToArray());
        }

        [Test]
        public void Volume_OfACylinder_IsAreaTimesHeight()
        {
            //Note: a ring with 16 sides is a little smaller than a circle
            Assert.AreEqual(Mathf.PI * 4 * 3, Create((1, 2), (4, 2)).Volume, 1.1f);
        }

        [Test]
        public void FindHeight_InACylinder_FollowsTheVolume()
        {
            var shape = Create((1, 2), (4, 2));
            Assert.AreEqual(1, shape.FindHeight(0), 0.001f);
            Assert.AreEqual(2.5f, shape.FindHeight(0.5f), 0.001f);
            Assert.AreEqual(4, shape.FindHeight(1), 0.001f);
        }

        [Test]
        public void FindHeight_InACone_RisesFastAtTheTip()
        {
            Assert.AreEqual(0.5f, Create((0, 0), (1, 1)).FindHeight(0.125f), 0.001f);
        }

        [Test]
        public void FindHeight_InANeck_RisesFast()
        {
            var shape = Create((0, 2), (1, 2), (1, 0.5f), (5, 0.5f));
            Assert.AreEqual(0.5f, shape.FindHeight(0.4f), 0.001f);
            Assert.AreEqual(3, shape.FindHeight(0.9f), 0.001f);
        }

        [Test]
        public void LiquidMesh_ReachesTheLevelAndStaysInTheVessel()
        {
            var shape = Create((0, 1), (1, 2), (3, 0.5f));
            var mesh = new Mesh();
            LiquidMesh.Build(mesh, shape, 2);
            Assert.AreEqual(2, mesh.bounds.max.y, 0.001f);
            Assert.AreEqual(0, mesh.bounds.min.y, 0.001f);
            foreach (var vertex in mesh.vertices)
                Assert.LessOrEqual(new Vector2(vertex.x, vertex.z).magnitude, shape.GetRadius(vertex.y, 0) + 0.001f);
            Object.DestroyImmediate(mesh);
        }

        [Test]
        public void LiquidMesh_LooksOutwards()
        {
            var mesh = new Mesh();
            LiquidMesh.Build(mesh, Create((0, 1), (1, 1)), 0.5f);
            var (vertices, triangles) = (mesh.vertices, mesh.triangles);
            var middle = Vector3.up * 0.25f;
            for (var i = 0; i < triangles.Length; i += 3)
            {
                Vector3 a = vertices[triangles[i]], b = vertices[triangles[i + 1]], c = vertices[triangles[i + 2]];
                Assert.Greater(Vector3.Dot(Vector3.Cross(b - a, c - a), (a + b + c) / 3 - middle), 0);
            }

            Object.DestroyImmediate(mesh);
        }

        [Test]
        public void Bake_FindsTheInsideOfAGlass()
        {
            var (vertices, triangles) = CreateGlass(8, inner: 1, outer: 1.2f, floor: 0.3f, height: 4);
            var shape = VesselBaker.Bake(vertices, triangles);
            Assert.AreEqual(0.3f, shape.Bottom, 0.02f);
            Assert.AreEqual(4, shape.Top, 0.02f);
            Assert.AreEqual(1, shape.GetRadius(2, 0), 0.03f);
            //Note: the middle of a side is closer than a corner
            Assert.AreEqual(Mathf.Cos(Mathf.PI / 8), shape.GetRadius(2, 1), 0.03f);
        }

        [Test]
        public void FindPath_GoesOverTheRimsAndEndsInTheLiquid()
        {
            Vector3 start = new(0, 3, 0), mouth = new(5, 2, 1), end = new(5, 0.4f, 1);
            var path = GasTubeDisplay.FindPath(start, mouth, end);
            Assert.AreEqual(start, path[0]);
            Assert.AreEqual(end, path[^1]);
            Assert.Less(Vector3.Distance(mouth, path[^2]), 0.001f);
            Assert.Greater(path.Max(point => point.y), 3.3f);
        }

        private static (Vector3[] Vertices, int[] Triangles) CreateGlass(int sides, float inner, float outer, float floor,
            float height)
        {
            var profile = new[] { (0f, floor), (inner, floor), (inner, height), (outer, height), (outer, 0f), (0f, 0f) };
            var vertices = profile.SelectMany(point => Enumerable.Range(0, sides).Select(side =>
            {
                var angle = 2 * Mathf.PI * side / sides;
                return new Vector3(point.Item1 * Mathf.Cos(angle), point.Item2, point.Item1 * Mathf.Sin(angle));
            })).ToArray();
            var triangles = Enumerable.Range(0, profile.Length - 1).SelectMany(ring => Enumerable.Range(0, sides)
                .SelectMany(side =>
                {
                    int a = ring * sides + side, b = ring * sides + (side + 1) % sides;
                    return new[] { a, b, a + sides, b, b + sides, a + sides };
                })).ToArray();
            return (vertices, triangles);
        }
    }
}
