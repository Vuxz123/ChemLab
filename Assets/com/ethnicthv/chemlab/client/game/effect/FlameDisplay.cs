using UnityEngine;
using UnityEngine.VFX;

namespace com.ethnicthv.chemlab.client.game.effect
{
    /// <summary>
    /// The sound and the light of a flame.
    /// </summary>
    public class FlameDisplay
    {
        private const float Brightness = 14;
        private const float Range = 14;
        private const float LightHeight = 1;

        // The picture of the flame is orange, this makes it white
        private static readonly Vector4 Whitening = new(0.9f, 1.5f, 4, 1);

        private readonly Transform _owner;
        private readonly Vector3 _place;
        private LoopSound _sound;
        private Light _light;

        /// <param name="owner"> What burns </param>
        /// <param name="flame"> Where the flame is </param>
        public FlameDisplay(Transform owner, Transform flame)
        {
            _owner = owner;
            _place = owner.InverseTransformPoint(flame.position) + Vector3.up * LightHeight;
        }

        /// <param name="color"> The color of its light </param>
        /// <param name="size"> 1 for a burner </param>
        public void Show(Color color, float size = 1)
        {
            if (_sound == null)
            {
                _sound = LoopSound.Create(_owner, EffectAssets.Instance.flame);
                _light = new GameObject("Light").AddComponent<Light>();
                _light.transform.SetParent(_owner, false);
                _light.transform.localPosition = _place;
                _light.type = LightType.Point;
                _light.range = Range;
            }

            _sound.Volume = 0.6f * size;
            _light.enabled = true;
            _light.color = color;
            _light.intensity = Brightness * size * (0.85f + 0.3f * Mathf.PerlinNoise1D(8 * Time.time));
        }

        public static void SetColor(VisualEffect flame, Color color)
        {
            flame.SetVector4("Color", Vector4.Scale(color, Whitening));
        }

        public void Hide()
        {
            if (_sound == null) return;
            _sound.Volume = 0;
            _light.enabled = false;
        }
    }
}
