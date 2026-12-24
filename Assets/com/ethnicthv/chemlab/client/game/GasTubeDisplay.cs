using UnityEngine;

namespace com.ethnicthv.chemlab.client.game
{
    /// <summary>
    /// Draws the tube between two vessels: an arc from mouth to mouth, then down into the liquid.
    /// </summary>
    public class GasTubeDisplay
    {
        private const int ArcPoints = 24;
        private const float Width = 0.09f;
        private const float SmallestHeight = 0.6f;

        private readonly Transform _owner;
        private LineRenderer _line;

        public GasTubeDisplay(Transform owner)
        {
            _owner = owner;
        }

        public void Hide()
        {
            if (_line != null) _line.enabled = false;
        }

        /// <param name="start"> The mouth of the vessel that gives the gas </param>
        /// <param name="to"> What gets it </param>
        public void Show(Material material, Vector3 start, IGasReceiver to)
        {
            if (_line == null) _line = Create(material);
            _line.enabled = true;
            _line.SetPositions(FindPath(start, to.GasMouth, to.GasEnd));
        }

        /// <param name="start"> The mouth of the vessel that gives the gas </param>
        /// <param name="mouth"> The mouth of the vessel that gets it </param>
        /// <param name="end"> The end of the tube in that vessel </param>
        public static Vector3[] FindPath(Vector3 start, Vector3 mouth, Vector3 end)
        {
            var path = new Vector3[ArcPoints + 1];
            //Note: both ends of the arc are vertical, so the tube does not cut through the glass
            var top = Mathf.Max(start.y, mouth.y) + SmallestHeight + 0.2f * Vector3.Distance(start, mouth);
            var startTop = new Vector3(start.x, top, start.z);
            var mouthTop = new Vector3(mouth.x, top, mouth.z);
            for (var i = 0; i < ArcPoints; i++)
            {
                var part = i / (ArcPoints - 1f);
                var left = 1 - part;
                path[i] = left * left * left * start + 3 * left * left * part * startTop +
                          3 * left * part * part * mouthTop + part * part * part * mouth;
            }

            path[ArcPoints] = end;
            return path;
        }

        private LineRenderer Create(Material material)
        {
            var line = new GameObject("Gas Tube").AddComponent<LineRenderer>();
            line.transform.SetParent(_owner, false);
            line.sharedMaterial = material;
            line.useWorldSpace = true;
            line.positionCount = ArcPoints + 1;
            line.numCornerVertices = 4;
            line.numCapVertices = 4;
            line.widthMultiplier = Width;
            return line;
        }
    }
}
