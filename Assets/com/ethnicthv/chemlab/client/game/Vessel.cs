using UnityEngine;

namespace com.ethnicthv.chemlab.client.game
{
    /// <summary>
    /// The glass of a container. It knows its inside, so it can show the liquid and where gas goes in and out.
    /// </summary>
    public class Vessel : MonoBehaviour
    {
        // A full vessel still has some room under the rim.
        public const float FullPart = 0.9f;

        private const float SmallestChange = 0.0005f;
        private const float TubeEnd = 0.15f;
        private const float BubbleRoom = 0.6f;

        [SerializeField] private VesselShape shape;
        [SerializeField] private MeshFilter liquid;
        [SerializeField] private Material tubeMaterial;

        private Mesh _mesh;
        private Material _material;
        private float _fill = -1;
        private MeshFilter _sediment;
        private float _sedimentFill = -1;

        public VesselShape Shape => shape;
        public Material TubeMaterial => tubeMaterial;
        public Vector3 Mouth => transform.TransformPoint(Vector3.up * shape.Top);

        /// <summary>
        /// Where a tube through the mouth ends, close to the bottom.
        /// </summary>
        public Vector3 Depth => transform.TransformPoint(Vector3.up * Mathf.Lerp(shape.Bottom, shape.Top, TubeEnd));

        public void Setup(VesselShape newShape, MeshFilter newLiquid, Material newTubeMaterial)
        {
            shape = newShape;
            liquid = newLiquid;
            tubeMaterial = newTubeMaterial;
        }

        public void ShowLiquid(float fill, Color color)
        {
            if (_mesh == null)
            {
                _mesh = new Mesh { name = "Liquid" };
                _mesh.MarkDynamic();
                liquid.sharedMesh = _mesh;
                _material = liquid.GetComponent<Renderer>().material;
            }

            if (Mathf.Abs(fill - _fill) > SmallestChange)
            {
                _fill = fill;
                LiquidMesh.Build(_mesh, shape, GetLevel(fill));
            }

            _material.color = color;
            liquid.gameObject.SetActive(true);
        }

        /// <summary>
        /// Show the solids on the bottom, in front of the liquid.
        /// </summary>
        public void ShowSediment(float fill, Color color)
        {
            if (_sediment == null)
            {
                _sediment = Instantiate(liquid, liquid.transform.parent);
                _sediment.name = "Sediment";
                _sediment.sharedMesh = new Mesh { name = "Sediment" };
                _sediment.GetComponent<Renderer>().sortingOrder++;
            }

            if (Mathf.Abs(fill - _sedimentFill) > SmallestChange)
            {
                _sedimentFill = fill;
                LiquidMesh.Build(_sediment.sharedMesh, shape, GetLevel(fill));
            }

            color.a = 1;
            _sediment.GetComponent<Renderer>().material.color = color;
            _sediment.gameObject.SetActive(true);
        }

        public void HideSediment()
        {
            if (_sediment != null) _sediment.gameObject.SetActive(false);
        }

        /// <summary>
        /// Where the liquid leaves when the vessel is tilted.
        /// </summary>
        public Vector3 FindLowestOfRim()
        {
            var lowest = Mouth;
            for (var side = 0; side < VesselShape.Sides; side++)
            {
                var point = transform.TransformPoint(Vector3.up * shape.Top +
                                                     VesselShape.GetDirection(side) * shape.GetRadius(shape.Top, side));
                if (point.y < lowest.y) lowest = point;
            }

            return lowest;
        }

        public void HideLiquid()
        {
            liquid.gameObject.SetActive(false);
        }

        /// <summary>
        /// The room for bubbles in the liquid, seen from this vessel.
        /// </summary>
        public Bounds GetBubbleRoom(float fill)
        {
            var level = GetLevel(fill);
            var middle = (shape.Bottom + level) / 2;
            var width = 2 * BubbleRoom * Mathf.Min(shape.GetSmallestRadius(middle), shape.GetSmallestRadius(level));
            return new Bounds(Vector3.up * middle, new Vector3(width, level - shape.Bottom, width));
        }

        private float GetLevel(float fill)
        {
            return shape.FindHeight(fill * FullPart);
        }

        private void OnDestroy()
        {
            Destroy(_mesh);
            Destroy(_material);
            if (_sediment != null) Destroy(_sediment.sharedMesh);
        }
    }
}
