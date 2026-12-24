using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.client.api.core.game;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.game.label
{
    /// <summary>
    /// The outside of a thing, where a label can be stuck on.
    /// </summary>
    public class LabelSurface
    {
        // Parts of the wanted size, a label gets smaller on small things
        private static readonly float[] Sizes = { 1, 0.8f, 0.65f, 0.5f, 0.4f, 0.3f, 0.22f };

        // From its middle to its edge, in degrees. Farther around, it could not be read
        private const float LargestTurn = 65;

        // Triangles are a little larger, so that nothing slips through between two of them
        private const float Overlap = 1e-4f;

        // Under a label, so that it does not cut into the surface
        private const float Lift = 0.012f;

        // What is in a tool and is no part of its outside
        private static readonly string[] Contents = { "Liquid", "Solid", "Heap" };

        private delegate bool Hit(Ray ray, float distance, out Vector3 point, out Vector3 normal);

        private readonly Hit _hit;

        /// <summary> What the label moves with </summary>
        public Transform Owner { get; }

        private LabelSurface(Transform owner, Hit hit)
        {
            Owner = owner;
            _hit = hit;
        }

        /// <param name="target"> What the player looks at </param>
        public static LabelSurface Of(Collider target)
        {
            var tool = target.GetComponentInParent<IInteractable>() as Component;
            if (tool != null) return Of(tool.transform, FindParts(tool));
            var owner = FindOwner(target);
            var own = target is MeshCollider ? null : target.GetComponent<MeshFilter>();
            return own != null && own.sharedMesh != null && own.sharedMesh.isReadable
                ? Of(owner, new[] { own })
                : new LabelSurface(owner, HitCollider);

            bool HitCollider(Ray ray, float distance, out Vector3 point, out Vector3 normal)
            {
                var isHit = target.Raycast(ray, out var hit, distance);
                (point, normal) = (hit.point, hit.normal);
                return isHit;
            }
        }

        /// <returns> What a label on this furniture moves with. It must not be stretched </returns>
        public static Transform FindOwner(Collider target)
        {
            var owner = target.transform;
            while (owner.parent != null && !IsUniform(owner.lossyScale)) owner = owner.parent;
            return owner;
        }

        public static LabelSurface Of(Transform owner, IEnumerable<MeshFilter> parts)
        {
            var corners = new List<Vector3>();
            foreach (var part in parts)
            {
                var toWorld = part.transform.localToWorldMatrix;
                var vertices = part.sharedMesh.vertices;
                corners.AddRange(part.sharedMesh.triangles.Select(corner => toWorld.MultiplyPoint3x4(vertices[corner])));
            }

            return new LabelSurface(owner, HitTriangles);

            bool HitTriangles(Ray ray, float distance, out Vector3 point, out Vector3 normal)
            {
                var nearest = distance;
                (point, normal) = (default, default);
                for (var i = 0; i < corners.Count; i += 3)
                {
                    if (!TryHitTriangle(ray, corners[i], corners[i + 1], corners[i + 2], out var place) || place > nearest) continue;
                    nearest = place;
                    point = ray.GetPoint(place);
                    normal = Vector3.Cross(corners[i + 1] - corners[i], corners[i + 2] - corners[i]).normalized;
                }

                if (Vector3.Dot(normal, ray.direction) > 0) normal = -normal;
                return normal != Vector3.zero;
            }
        }

        public bool TryHit(Ray ray, float distance, out Vector3 point, out Vector3 normal)
        {
            return _hit(ray, distance, out point, out normal);
        }

        /// <summary>
        /// Find a label of this size or a smaller one that lies on the surface everywhere.
        /// </summary>
        /// <param name="point"> The middle of the label </param>
        /// <param name="normal"> Away from the surface </param>
        /// <param name="up"> Where the letters point to </param>
        /// <param name="size"> The wanted size </param>
        /// <param name="shape"> Where it is </param>
        public bool TryCover(Vector3 point, Vector3 normal, Vector3 up, Vector2 size, out LabelShape shape)
        {
            shape = null;
            var top = Vector3.ProjectOnPlane(up, normal);
            if (top.sqrMagnitude < 1e-4f) top = Vector3.ProjectOnPlane(Vector3.forward, normal);
            if (top.sqrMagnitude < 1e-4f) top = Vector3.ProjectOnPlane(Vector3.right, normal);
            var upright = Quaternion.LookRotation(-normal, top);
            //Note: on something long and thin the letters go along it
            foreach (var rotation in new[] { upright, upright * Quaternion.Euler(0, 0, 90) })
            foreach (var part in Sizes)
            {
                if (TryWrap(new Pose(point, rotation), part * size, out shape)) return true;
            }

            return false;
        }

        //Note: like paper, it is laid on from the middle to its edges, so it keeps its size on round things
        private bool TryWrap(Pose pose, Vector2 size, out LabelShape shape)
        {
            const int middleColumn = LabelShape.Columns / 2, middleRow = LabelShape.Rows / 2;
            shape = null;
            var points = new Vector3[LabelShape.PointCount];
            var (right, up) = (pose.right, pose.up);
            var middle = (Point: pose.position, Normal: -pose.forward);
            foreach (var side in new[] { 1, -1 })
            {
                var (place, across) = (middle, side * right);
                for (var column = 0; column <= middleColumn; column++)
                {
                    if (column > 0 && !TryStep(ref place, ref across, size.x / LabelShape.Columns)) return false;
                    foreach (var end in new[] { 1, -1 })
                    {
                        var (point, along) = (place, end * up);
                        for (var row = 0; row <= middleRow; row++)
                        {
                            if (row > 0 && !TryStep(ref point, ref along, size.y / LabelShape.Rows)) return false;
                            var index = (middleRow + end * row) * (LabelShape.Columns + 1) + middleColumn + side * column;
                            points[index] = Quaternion.Inverse(pose.rotation) * (point.Point + Lift * point.Normal - pose.position);
                        }
                    }
                }
            }

            shape = new LabelShape(pose, size, points);
            return true;

            bool TryStep(ref (Vector3 Point, Vector3 Normal) place, ref Vector3 direction, float length)
            {
                direction = Vector3.ProjectOnPlane(direction, place.Normal).normalized;
                var start = place.Point + length * direction + 1.5f * length * place.Normal;
                if (!_hit(new Ray(start, -place.Normal), 3 * length, out var point, out var normal)) return false;
                place = (point, normal);
                return Vector3.Angle(normal, middle.Normal) < LargestTurn;
            }
        }

        private static IEnumerable<MeshFilter> FindParts(Component tool)
        {
            return tool.GetComponentsInChildren<MeshFilter>().Where(part =>
                part.sharedMesh != null && part.sharedMesh.isReadable && !Contents.Contains(part.name) &&
                part.TryGetComponent<MeshRenderer>(out var renderer) && renderer.enabled &&
                part.GetComponentInParent<Sticker>() == null &&
                part.GetComponentInParent<IInteractable>() as Component == tool);
        }

        private static bool IsUniform(Vector3 scale)
        {
            return Mathf.Approximately(scale.x, scale.y) && Mathf.Approximately(scale.y, scale.z);
        }

        private static bool TryHitTriangle(Ray ray, Vector3 a, Vector3 b, Vector3 c, out float distance)
        {
            distance = 0;
            var (first, second) = (b - a, c - a);
            var across = Vector3.Cross(ray.direction, second);
            var size = Vector3.Dot(first, across);
            if (Mathf.Abs(size) < 1e-9f) return false;
            var offset = ray.origin - a;
            var u = Vector3.Dot(offset, across) / size;
            if (u < -Overlap || u > 1 + Overlap) return false;
            var other = Vector3.Cross(offset, first);
            var v = Vector3.Dot(ray.direction, other) / size;
            if (v < -Overlap || u + v > 1 + Overlap) return false;
            distance = Vector3.Dot(second, other) / size;
            return distance >= 0;
        }
    }
}
