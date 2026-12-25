using UnityEngine;

namespace com.ethnicthv.chemlab.client.game.effect
{
    /// <summary>
    /// A light that goes out at once and removes itself.
    /// </summary>
    public class Flash : MonoBehaviour
    {
        private const float Seconds = 0.3f;

        private Light _light;
        private float _brightness;
        private float _age;

        public void Setup(Color color, float brightness, float range)
        {
            _brightness = brightness;
            _light = gameObject.AddComponent<Light>();
            _light.type = LightType.Point;
            _light.color = color;
            _light.range = range;
            _light.intensity = brightness;
        }

        private void Update()
        {
            _age += Time.deltaTime;
            var left = Mathf.Max(0, 1 - _age / Seconds);
            _light.intensity = _brightness * left * left;
            if (left <= 0) Destroy(gameObject);
        }
    }
}
