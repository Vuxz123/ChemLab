using com.ethnicthv.chemlab.client.game.tool;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.game.effect
{
    /// <summary>
    /// Shows a drop that falls from the tip of a tool, with its sound at the end.
    /// </summary>
    public class DropDisplay
    {
        // 15 units are a meter
        private const float Gravity = 9.8f * 15;
        private const float Width = 0.07f;
        private const float Length = 0.05f;
        private const float SmallestAlpha = 0.7f;

        private readonly LineRenderer _line;
        private Vector3 _start;
        private Vector3 _end;
        private Color _color;
        private float _seconds;

        public DropDisplay(Transform owner, Material material)
        {
            _line = Stream.Create(owner, material);
            _line.enabled = false;
        }

        public void Fall(Vector3 start, Vector3 end, Color color)
        {
            color.a = Mathf.Max(color.a, SmallestAlpha);
            (_start, _end, _color, _seconds) = (start, end, color, 0);
            _line.enabled = true;
        }

        public void Update()
        {
            if (!_line.enabled) return;
            _seconds += Time.deltaTime;
            var place = _start + Vector3.down * Gravity * _seconds * _seconds / 2;
            if (place.y > _end.y)
            {
                Stream.Show(_line, place, place + Vector3.down * Length, _color, Width);
                return;
            }

            _line.enabled = false;
            LabSound.Play(EffectAssets.Instance.drop, _end, 0.5f);
        }
    }
}
