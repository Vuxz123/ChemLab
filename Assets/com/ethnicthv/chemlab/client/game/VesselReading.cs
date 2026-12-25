using System;
using System.Globalization;
using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.core.game.hand;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.game
{
    /// <summary>
    /// What the player is told about a vessel without measuring: never what is in it, nor how much.
    /// </summary>
    public static class VesselReading
    {
        // In milliliters, from here on nobody sees a tenth
        private const float Large = 10;

        /// <returns> Null if there is nothing to tell </returns>
        public static string Get(BottleBehaviour bottle)
        {
            //Note: the other end can be destroyed, which only Unity knows
            return bottle.GasReceiver is Component receiver && receiver != null
                ? $"gas goes to {ToolDescription.GetName(receiver)}"
                : null;
        }

        /// <summary> For a tool that measures volumes itself </summary>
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
