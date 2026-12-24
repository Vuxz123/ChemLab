using UnityEngine;

namespace com.ethnicthv.chemlab.client.game.effect
{
    /// <summary>
    /// The solids in a liquid at rest sink slowly to the bottom. What is there stays when the liquid is poured out.
    /// </summary>
    public class Sedimentation
    {
        // Until everything lies on the bottom, in seconds
        public const float Duration = 40;

        private const float StirDuration = 2;

        // Less than this is taken along by the liquid
        private const float SmallestLayer = 0.2f;

        private float _grams;
        private float _settledGrams;

        /// <summary> Which part of the solids is on the bottom, from 0 to 1 </summary>
        public float Part => _grams <= 0 ? 0 : Mathf.Clamp01(_settledGrams / _grams);

        /// <summary> Which part stays there when the liquid is poured out </summary>
        public float LyingPart => Part < SmallestLayer ? 0 : Part;

        /// <param name="grams"> All solids in the liquid </param>
        /// <param name="seconds"> The time that has passed </param>
        /// <param name="isStirred"> Whether bubbles keep them floating </param>
        public void Update(float grams, float seconds, bool isStirred)
        {
            _grams = grams;
            var change = isStirred ? -seconds / StirDuration : seconds / Duration;
            _settledGrams = Mathf.Clamp(_settledGrams + change * grams, 0, grams);
        }

        /// <summary> A centrifuge does it at once </summary>
        public void Settle(float grams)
        {
            _grams = grams;
            _settledGrams = grams;
        }

        public void Stir()
        {
            _settledGrams = 0;
        }
    }
}
