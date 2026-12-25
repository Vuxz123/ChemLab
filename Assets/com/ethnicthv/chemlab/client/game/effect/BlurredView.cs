using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace com.ethnicthv.chemlab.client.game.effect
{
    /// <summary>
    /// Blurs what the player sees, the far things first.
    /// </summary>
    public class BlurredView
    {
        // Above the volumes of the scene
        private const float Priority = 100;

        // Where the blur starts and where it is full, as seen from the eyes. First with hardly any, then with all of it
        private static readonly Vector2 Weakest = new(30, 90);
        private static readonly Vector2 Strongest = new(0, 1);

        private Volume _volume;
        private DepthOfField _depth;

        /// <param name="strength"> From 0 to 1 </param>
        public void Set(float strength)
        {
            if (_volume == null)
            {
                if (strength <= 0) return;
                Create();
            }

            _volume.enabled = strength > 0;
            var range = Vector2.Lerp(Weakest, Strongest, Mathf.Sqrt(strength));
            _depth.gaussianStart.Override(range.x);
            _depth.gaussianEnd.Override(range.y);
            _depth.gaussianMaxRadius.Override(Mathf.Lerp(0.5f, 1.5f, strength));
        }

        private void Create()
        {
            _volume = new GameObject("Blurred View").AddComponent<Volume>();
            _volume.priority = Priority;
            //Note: the volume destroys this copy together with itself
            _depth = _volume.profile.Add<DepthOfField>();
            _depth.mode.Override(DepthOfFieldMode.Gaussian);
        }
    }
}
