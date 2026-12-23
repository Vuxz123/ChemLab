using UnityEngine;
using UnityEngine.VFX;

namespace com.ethnicthv.chemlab.client.game
{
    /// <summary>
    /// Draws the bubbles of the gas that leaves a container.
    /// </summary>
    public class BubbleDisplay
    {
        private const float Darkening = 0.1f;
        // The bubbles start in the lower part of the liquid.
        private const float StartPart = 0.4f;

        private readonly VisualEffect _bubbles;

        public BubbleDisplay(VisualEffect bubbles)
        {
            _bubbles = bubbles;
        }

        /// <param name="gasColor"> The color of the gas </param>
        /// <param name="room"> The room for the bubbles in the liquid </param>
        public void Show(Color gasColor, Bounds room)
        {
            var startSize = Vector3.Scale(room.size, new Vector3(1, StartPart, 1));
            _bubbles.SetVector3("SpawnArea_size", startSize);
            _bubbles.SetVector3("SpawnArea_center", room.min + new Vector3(room.extents.x, startSize.y / 2, room.extents.z));
            _bubbles.SetVector3("AliveArea_size", room.size);
            _bubbles.SetVector3("AliveArea_center", room.center);
            _bubbles.Play();

            //Note: add some black to the color to make it darker
            gasColor.r = Mathf.Max(0, gasColor.r - Darkening);
            gasColor.g = Mathf.Max(0, gasColor.g - Darkening);
            gasColor.b = Mathf.Max(0, gasColor.b - Darkening);

            _bubbles.SetVector4("Color", gasColor);
        }

        public void Hide()
        {
            _bubbles.Stop();
        }
    }
}
