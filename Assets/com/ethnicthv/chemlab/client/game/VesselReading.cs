using System;
using System.Globalization;
using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.core.game.hand;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.game
{
    /// <summary>
    /// What a player sees of a vessel from outside: how full it is, but never what is in it.
    /// </summary>
    public static class VesselReading
    {
        // In milliliters, from here on nobody sees a tenth
        private const float Large = 10;

        public static string Get(BottleBehaviour bottle)
        {
            var volume = Get(bottle, "");
            //Note: the other end can be destroyed, which only Unity knows
            return bottle.GasReceiver is Component receiver && receiver != null
                ? $"{volume}, gas goes to {ToolDescription.GetName(receiver)}"
                : volume;
        }

        /// <param name="setting"> Before the size of an empty container, as "set to " </param>
        public static string Get(IMixtureContainer container, string setting)
        {
            var most = WriteNumber(container.GetMaxVolume());
            return container.IsEmpty() ? $"empty, {setting}{most} mL" : $"{WriteNumber(container.GetVolume())} / {most} mL";
        }

        private static string WriteNumber(float liters)
        {
            var milliliters = 1000 * liters;
            return milliliters.ToString(Math.Round(milliliters, 1) < Large ? "0.#" : "0", CultureInfo.InvariantCulture);
        }
    }
}
