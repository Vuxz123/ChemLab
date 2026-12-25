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
        /// <returns> Null if there is nothing to tell </returns>
        public static string Get(BottleBehaviour bottle)
        {
            //Note: the other end can be destroyed, which only Unity knows
            return bottle.GasReceiver is Component receiver && receiver != null
                ? $"gas goes to {ToolDescription.GetName(receiver)}"
                : null;
        }
    }
}
