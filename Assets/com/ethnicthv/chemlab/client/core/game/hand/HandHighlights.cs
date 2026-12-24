using System;
using com.ethnicthv.chemlab.client.game.effect;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.core.game.hand
{
    /// <summary>
    /// Shows what the player looks at, and where the tool in the hand would be put.
    /// </summary>
    public sealed class HandHighlights : IDisposable
    {
        private const int TargetBit = 64;
        private const int PlaceBit = 32;

        private const float Width = 2.5f;
        private const float Fill = 0.07f;
        private const float PlaceFill = 0.35f;
        private const float FadeSeconds = 0.12f;

        private static readonly Color TargetColor = new(1, 0.83f, 0.37f, 0.95f);
        private static readonly Color PlaceColor = new(0.75f, 0.92f, 1, 0.6f);
        private static readonly Color BlockedColor = new(1, 0.35f, 0.3f, 0.6f);

        private readonly Highlight _target = new(TargetBit, false);
        private readonly Highlight _place = new(PlaceBit, false, false);
        private Transform _shown;
        private float _strength;

        /// <param name="target"> What the player looks at, null if it is nothing to use </param>
        /// <param name="seconds"> Since the last time </param>
        public void ShowTarget(Transform target, float seconds)
        {
            if (target != _shown) _strength = 0;
            _shown = target;
            if (target == null) return;
            _strength = Mathf.MoveTowards(_strength, 1, seconds / FadeSeconds);
            var color = TargetColor;
            color.a *= _strength;
            _target.SetStyle(color, Width, Fill);
            _target.Draw(target);
        }

        public void ShowPlace(Transform tool, Pose place, bool isFree)
        {
            _place.SetStyle(isFree ? PlaceColor : BlockedColor, Width, PlaceFill);
            _place.Draw(tool, Matrix4x4.TRS(place.position, place.rotation, tool.lossyScale) * tool.worldToLocalMatrix);
        }

        public void Dispose()
        {
            _target.Dispose();
            _place.Dispose();
        }
    }
}
