using com.ethnicthv.chemlab.client.api.core.game;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.game
{
    /// <summary>
    /// Pours by hand: a little at first, then faster.
    /// </summary>
    public static class Pouring
    {
        // In liters per second
        private const float FirstRate = 0.004f;
        private const float HighestRate = 0.3f;
        private const float Acceleration = 0.04f;

        // Of the size of a container, this is lost when numbers are rounded
        private const float Rounding = 1E-5f;

        /// <param name="seconds"> Since the start </param>
        /// <returns> In liters per second </returns>
        public static float GetRate(float seconds)
        {
            return Mathf.Min(HighestRate, FirstRate + Acceleration * seconds * seconds);
        }

        /// <summary>
        /// Pour as much of the volume as there is and as there is room for.
        /// </summary>
        /// <returns> What was poured, in liters </returns>
        public static float Pour(IMixtureContainer from, IMixtureContainer to, float volume)
        {
            if (from.IsEmpty() || IsFull(to)) return 0;
            var room = to.GetMaxVolume() * (1 - Rounding / 2) - to.GetVolume();
            volume = Mathf.Min(volume, from.GetPourableVolume(), room);
            return from.TryPourInto(to, volume) ? volume : 0;
        }

        public static bool IsFull(IMixtureContainer container)
        {
            return container.GetMaxVolume() - container.GetVolume() <= Rounding * container.GetMaxVolume();
        }
    }
}
