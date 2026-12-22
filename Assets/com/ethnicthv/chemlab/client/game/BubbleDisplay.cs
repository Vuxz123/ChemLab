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

        private readonly VisualEffect _bubbles;

        public BubbleDisplay(VisualEffect bubbles)
        {
            _bubbles = bubbles;
        }

        public void Show(Color gasColor)
        {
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
