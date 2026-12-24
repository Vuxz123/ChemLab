using UnityEngine;

namespace com.ethnicthv.chemlab.client.ui.hand
{
    /// <summary>
    /// Where the marker of a thing is on the screen: at the thing, or at the edge that is nearest to it.
    /// </summary>
    public readonly struct MarkerPlace
    {
        /// <summary> Seen from the middle of the screen </summary>
        public Vector2 Position { get; }

        /// <summary> Whether the player has to turn to see the thing </summary>
        public bool IsOutside { get; }

        private MarkerPlace(Vector2 position, bool isOutside)
        {
            Position = position;
            IsOutside = isOutside;
        }

        /// <param name="view"> The place in the view of a camera, from 0 to 1, and how far in front of it </param>
        /// <param name="size"> Of the screen </param>
        /// <param name="margin"> How far the marker stays away from the edges </param>
        public static MarkerPlace Find(Vector3 view, Vector2 size, float margin)
        {
            var position = Vector2.Scale(new Vector2(view.x - 0.5f, view.y - 0.5f), size);
            var limit = size / 2 - Vector2.one * margin;
            var isBehind = view.z <= 0;
            //Note: a camera sees what is behind it mirrored, and the player can only turn to the side to see it
            if (isBehind) return new MarkerPlace(new Vector2(position.x > 0 ? -limit.x : limit.x, 0), true);
            if (Mathf.Abs(position.x) <= limit.x && Mathf.Abs(position.y) <= limit.y)
                return new MarkerPlace(position, false);

            var scale = Mathf.Min(limit.x / Mathf.Max(Mathf.Abs(position.x), 0.001f),
                limit.y / Mathf.Max(Mathf.Abs(position.y), 0.001f));
            return new MarkerPlace(position * scale, true);
        }
    }
}
