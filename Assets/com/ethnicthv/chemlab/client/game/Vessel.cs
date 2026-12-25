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
        private const float SmallestDensity = 0.02f;
        private const float SmallestLayer = 0.005f;
        private const float TubeEnd = 0.15f;
        private const float BubbleRoom = 0.8f;

        // In a square meter
        private const float SquareCentimeters = 10000;

        [SerializeField] private VesselShape shape;
        [SerializeField] private MeshFilter liquid;
        [SerializeField] private Material tubeMaterial;
        [Tooltip("The lines on the glass, they look forward. Empty if there are none")]
        [SerializeField] private Transform marks;

        /// <summary>
        /// Something that fills a part of the vessel.
        /// </summary>
        private class Body
        {
            private readonly MeshFilter _filter;
            private readonly Mesh _mesh;
            private readonly Material _material;
            private float _floor = -1;
            private float _level = -1;

            public Body(MeshFilter filter, string name)
            {
                _filter = filter;
                _filter.name = name;
                _mesh = new Mesh { name = name };
                _mesh.MarkDynamic();
                _filter.sharedMesh = _mesh;
                _material = _filter.GetComponent<Renderer>().material;
            }

            public bool Owns(MeshFilter filter) => _filter == filter;

            public void Show(VesselShape shape, float floor, float level, Color color)
            {
                if (Mathf.Abs(level - _level) > SmallestChange || Mathf.Abs(floor - _floor) > SmallestChange)
                {
                    (_floor, _level) = (floor, level);
                    LiquidMesh.Build(_mesh, shape, floor, level);
                }

                _material.color = color;
                _filter.gameObject.SetActive(true);
            }

            public void Hide()
            {
                _filter.gameObject.SetActive(false);
            }

            public void Destroy()
            {
                Object.Destroy(_mesh);
                Object.Destroy(_material);
            }
        }

        private Body _liquid;
        private Body _clearLiquid;
        private Body _boundary;
        private Body _sediment;
        private Body _gas;

        // Of the uppermost liquid
        private float? _surface;

        public VesselShape Shape => shape;
        public Material TubeMaterial => tubeMaterial;
        public Transform Marks => marks;

        /// <summary> Where the liquid ends, or the middle of an empty vessel </summary>
        public Vector3 Surface => transform.TransformPoint(Vector3.up * (_surface ?? (shape.Bottom + shape.Top) / 2));

        /// <summary> Where the liquid ends if the vessel is filled this far </summary>
        public static float FindLevel(VesselShape shape, float fill) => shape.FindHeight(fill * FullPart);

        public float MouthRadius => shape.GetSmallestRadius(shape.Top);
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

        /// <summary> Whether this shows something in the vessel, and is not the glass </summary>
        public bool IsContent(MeshFilter filter)
        {
            return filter == liquid || _liquid?.Owns(filter) == true || _clearLiquid?.Owns(filter) == true ||
                   _boundary?.Owns(filter) == true || _sediment?.Owns(filter) == true || _gas?.Owns(filter) == true;
        }

        public void ShowLiquid(float fill, Color color)
        {
            _liquid ??= new Body(liquid, "Liquid");
            _surface = GetLevel(fill);
            _liquid.Show(shape, shape.Bottom, GetLevel(fill), color);
        }

        /// <summary>
        /// Show two liquids and between them the part where they are mixed.
        /// </summary>
        /// <param name="fill"> How far up the upper one goes </param>
        /// <param name="boundaryFill"> How far up the boundary goes </param>
        /// <param name="lowerFill"> How far up the lower one goes </param>
        public void ShowLiquids(float fill, Color upperColor, float boundaryFill, Color boundaryColor, float lowerFill, Color lowerColor)
        {
            var (boundary, lower) = (GetLevel(boundaryFill), GetLevel(lowerFill));
            ShowLiquid(lowerFill, lowerColor);
            _clearLiquid ??= CreateBody("Clear Liquid", 0);
            _clearLiquid.Show(shape, boundary, GetLevel(fill), upperColor);
            _boundary ??= CreateBody("Boundary", 0);
            _boundary.Show(shape, lower, boundary, boundaryColor);
            _surface = GetLevel(fill);
        }

        public void HideBoundary()
        {
            _boundary?.Hide();
        }

        /// <summary>
        /// The area of the liquid at this height, in square meters.
        /// </summary>
        /// <param name="liters"> How much the vessel holds </param>
        public float GetArea(float fill, float liters)
        {
            return GetScale(liters) * shape.GetArea(GetLevel(fill));
        }

        /// <summary>
        /// The area of the opening, in square centimeters.
        /// </summary>
        /// <param name="liters"> How much the vessel holds </param>
        public float GetOpening(float liters)
        {
            return SquareCentimeters * GetScale(liters) * shape.GetArea(shape.Top);
        }

        //Note: the models are not as big as what they hold
        private float GetScale(float liters) => Mathf.Pow(liters / 1000 / (FullPart * shape.Volume), 2f / 3);

        /// <summary>
        /// Show a liquid whose solids sink: it becomes clear from the top.
        /// </summary>
        /// <param name="cloudyFill"> How far up it is still cloudy </param>
        public void ShowLiquid(float fill, Color clearColor, float cloudyFill, Color cloudyColor)
        {
            if (fill - cloudyFill < SmallestLayer)
            {
                ShowLiquid(fill, cloudyColor);
                _clearLiquid?.Hide();
                return;
            }

            _clearLiquid ??= CreateBody("Clear Liquid", 0);
            if (cloudyFill < SmallestLayer)
            {
                HideCloudyLiquid();
                _clearLiquid.Show(shape, shape.Bottom, GetLevel(fill), clearColor);
                _surface = GetLevel(fill);
                return;
            }

            ShowLiquid(cloudyFill, cloudyColor);
            _clearLiquid.Show(shape, GetLevel(cloudyFill), GetLevel(fill), clearColor);
            _surface = GetLevel(fill);
        }

        /// <summary>
        /// Show the solids on the bottom, in front of the liquid.
        /// </summary>
        public void ShowSediment(float fill, Color color)
        {
            _sediment ??= CreateBody("Sediment", 1);
            color.a = 1;
            _sediment.Show(shape, shape.Bottom, GetLevel(fill), color);
        }

        public void HideSediment()
        {
            _sediment?.Hide();
        }

        /// <summary>
        /// Show the gas between the liquid and the rim.
        /// </summary>
        /// <param name="fill"> How full the vessel is with liquid </param>
        /// <param name="color"> The color of the gas </param>
        /// <param name="density"> How much of what is behind it is hidden, from 0 to 1 </param>
        public void ShowGas(float fill, Color color, float density)
        {
            var level = GetLevel(fill);
            if (density < SmallestDensity || shape.Top - level < SmallestChange)
            {
                HideGas();
                return;
            }

            _gas ??= CreateBody("Gas", 0);
            color.a = density;
            _gas.Show(shape, level, shape.Top, color);
        }

        public void HideGas()
        {
            _gas?.Hide();
        }

        private Body CreateBody(string bodyName, int order)
        {
            var filter = Instantiate(liquid, liquid.transform.parent);
            filter.GetComponent<Renderer>().sortingOrder += order;
            return new Body(filter, bodyName);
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
            HideCloudyLiquid();
            _clearLiquid?.Hide();
            HideBoundary();
            _surface = null;
        }

        private void HideCloudyLiquid()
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
            return FindLevel(shape, fill);
        }

        private void OnDestroy()
        {
            _liquid?.Destroy();
            _clearLiquid?.Destroy();
            _boundary?.Destroy();
            _sediment?.Destroy();
            _gas?.Destroy();
        }
    }
}
