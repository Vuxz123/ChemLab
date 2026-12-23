using com.ethnicthv.chemlab.client.api.core.game;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.game.tool
{
    /// <summary>
    /// Moves a solid from a spoon or a dish to what the player looks at.
    /// </summary>
    public static class SolidTransfer
    {
        // In grams per second
        private const float Rate = 3;
        private const float Acceleration = 6;

        public static float GetGrams(float seconds, float usedSeconds)
        {
            return (Rate + Acceleration * usedSeconds) * seconds;
        }

        /// <returns> What would happen, null if the target takes no solids </returns>
        public static string GetUse(SolidPortion portion, GameObject target)
        {
            if (portion.IsEmpty) return null;
            if (target.GetComponentInParent<ISolidReceiver>() != null) return "Add solid";
            return target.GetComponentInParent<Sink>() != null ? "Throw away" : null;
        }

        /// <returns> What to tell the player </returns>
        public static string Put(SolidPortion portion, GameObject target, float seconds, float usedSeconds, ref float total)
        {
            if (portion.IsEmpty) return total > 0 ? $"Added {total:0.0} g" : null;

            var receiver = target.GetComponentInParent<ISolidReceiver>();
            if (receiver != null && !receiver.CanReceive(portion.Solid, out var problem)) return problem;

            var part = portion.Take(GetGrams(seconds, usedSeconds));
            receiver?.Receive(part.Solid, part.Moles, part.Water);
            total += part.Grams;
            return receiver == null ? null : $"Added {total:0.0} g";
        }
    }
}
