using UnityEngine;

namespace com.ethnicthv.chemlab.client.game
{
    /// <summary>
    /// Draws the tube between two bottles, as an arc over both of them.
    /// </summary>
    public class GasTubeDisplay
    {
        private const int Points = 24;
        private const float Width = 0.05f;
        private const int SortingOrderAbove = 1;

        private static readonly Color Glass = new(0.75f, 0.85f, 0.9f, 0.9f);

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

        /// <param name="from"> The bottle that gives the gas </param>
        /// <param name="to"> The bottle that gets it </param>
        public void Show(SpriteRenderer from, SpriteRenderer to)
        {
            if (_line == null) _line = Create(from);
            _line.enabled = true;

            var start = GetTop(from.bounds);
            var end = GetTop(to.bounds);
            var height = Vector3.up * (0.3f * from.bounds.size.y + 0.15f * Vector3.Distance(start, end));
            //Note: the end is in the liquid
            end = Vector3.Lerp(end, to.bounds.center, 0.9f);
            for (var i = 0; i < Points; i++)
            {
                var part = i / (Points - 1f);
                var left = 1 - part;
                _line.SetPosition(i, left * left * left * start + 3 * left * left * part * (start + 2 * height) +
                                     3 * left * part * part * (GetTop(to.bounds) + 2 * height) + part * part * part * end);
            }
        }

        private static Vector3 GetTop(Bounds bounds)
        {
            return new Vector3(bounds.center.x, bounds.max.y, bounds.center.z);
        }

        private LineRenderer Create(SpriteRenderer bottle)
        {
            var line = new GameObject("Gas Tube").AddComponent<LineRenderer>();
            line.transform.SetParent(_owner, false);
            //Note: the material of the sprites is always in the build
            line.sharedMaterial = bottle.sharedMaterial;
            line.sortingLayerID = bottle.sortingLayerID;
            line.sortingOrder = bottle.sortingOrder + SortingOrderAbove;
            line.useWorldSpace = true;
            line.positionCount = Points;
            line.numCornerVertices = 4;
            line.numCapVertices = 4;
            line.widthMultiplier = Width * bottle.bounds.size.y;
            line.startColor = line.endColor = Glass;
            return line;
        }
    }
}
