using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.game.room
{
    /// <summary>
    /// A flat place for tools, in a cabinet or on a bench. Its position is the middle of the surface, and tools stand
    /// next to each other along its x axis.
    /// </summary>
    public class Shelf : MonoBehaviour
    {
        // Between two tools
        public const float Gap = 0.2f;

        private const float Rounding = 0.001f;

        private static readonly List<Shelf> Shelves = new();

        [Tooltip("The width, height and depth of the free room")]
        [SerializeField] private Vector3 size;
        [Tooltip("Whether tools are stored here")]
        [SerializeField] private bool isStorage;

        public Vector3 Size => size;
        public bool IsStorage => isStorage;

        public void Setup(Vector3 newSize, bool forStorage)
        {
            size = newSize;
            isStorage = forStorage;
        }

        private void OnEnable()
        {
            Shelves.Add(this);
        }

        private void OnDisable()
        {
            Shelves.Remove(this);
        }

        /// <summary>
        /// Put the tool away, on the nearest shelf with enough room.
        /// </summary>
        public static bool TryStore(Transform tool, BoxCollider box)
        {
            return Shelves.Where(shelf => shelf.isStorage)
                .OrderBy(shelf => (shelf.transform.position - tool.position).sqrMagnitude)
                .Any(shelf => shelf.TryPlace(tool, box));
        }

        /// <summary>
        /// Put the tool on a free place of this shelf. It stays where it is if there is none.
        /// </summary>
        public bool TryPlace(Transform tool, BoxCollider box)
        {
            //Note: tools that were moved in this frame must be seen where they are now
            Physics.SyncTransforms();
            var bounds = GetLocalBounds(box);
            if (bounds.size.y > size.y || bounds.size.z > size.z) return false;
            if (!TryFindRoom(size.x, bounds.size.x, FindOccupied(box), out var center)) return false;

            var origin = transform.InverseTransformPoint(tool.position);
            var offset = new Vector3(center - bounds.center.x, -bounds.min.y, -bounds.center.z);
            tool.position = transform.TransformPoint(origin + offset);
            return true;
        }

        /// <summary>
        /// Find the free place that is nearest to the middle.
        /// </summary>
        public static bool TryFindRoom(float width, float itemWidth, IReadOnlyList<(float Min, float Max)> occupied,
            out float center)
        {
            var farthest = (width - itemWidth) / 2;
            var distance = itemWidth / 2 + Gap;
            var places = occupied.SelectMany(item => new[] { item.Min - distance, item.Max + distance })
                .Append(0)
                .Where(place => Mathf.Abs(place) <= farthest + Rounding)
                .Where(place => occupied.All(item =>
                    place <= item.Min - distance + Rounding || place >= item.Max + distance - Rounding))
                .OrderBy(Mathf.Abs).ToList();
            center = places.FirstOrDefault();
            return places.Count > 0;
        }

        private List<(float, float)> FindOccupied(BoxCollider item)
        {
            var middle = transform.TransformPoint(Vector3.up * size.y / 2);
            return Physics.OverlapBox(middle, size / 2, transform.rotation, 1 << item.gameObject.layer)
                .OfType<BoxCollider>().Where(other => other != item)
                .Select(GetLocalBounds)
                .Select(bounds => (bounds.min.x, bounds.max.x)).ToList();
        }

        private Bounds GetLocalBounds(BoxCollider box)
        {
            var toShelf = transform.worldToLocalMatrix * box.transform.localToWorldMatrix;
            var bounds = new Bounds(toShelf.MultiplyPoint3x4(box.center), Vector3.zero);
            for (var corner = 0; corner < 8; corner++)
            {
                var side = new Vector3((corner & 1) - 0.5f, (corner >> 1 & 1) - 0.5f, (corner >> 2) - 0.5f);
                bounds.Encapsulate(toShelf.MultiplyPoint3x4(box.center + Vector3.Scale(box.size, side)));
            }

            return bounds;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(Vector3.up * size.y / 2, size);
        }
    }
}
