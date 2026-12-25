using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.game.effect;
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

        // In seconds
        private const float SoundInterval = 0.18f;

        private static float _lastSound;

        public static float GetGrams(float seconds, float usedSeconds)
        {
            return (Rate + Acceleration * usedSeconds) * seconds;
        }

        /// <returns> What would happen, null if the target takes no solids </returns>
        public static string GetUse(ISolidPile pile, GameObject target)
        {
            if (pile.Solid == null) return null;
            if (target.GetComponentInParent<ISolidReceiver>() != null) return "Add solid";
            return target.GetComponentInParent<Sink>() != null ? "Throw away" : null;
        }

        /// <returns> What to tell the player </returns>
        public static string Put(ISolidPile pile, GameObject target, float seconds, float usedSeconds, ref float total)
        {
            if (pile.Solid == null) return total > 0 ? $"Added {total:0.0} g" : null;

            var receiver = target.GetComponentInParent<ISolidReceiver>();
            if (receiver != null && !receiver.CanReceive(pile.Solid, out var problem)) return problem;

            var part = pile.Take(GetGrams(seconds, usedSeconds));
            PlaySound(target.transform.position);
            receiver?.Receive(part.Solid, part.Moles, part.Water, part.Form);
            total += part.Grams;
            return receiver == null ? null : $"Added {total:0.0} g";
        }

        /// <summary> Call it as long as grains fall </summary>
        public static void PlaySound(Vector3 position)
        {
            if (Mathf.Abs(Time.time - _lastSound) < SoundInterval) return;
            _lastSound = Time.time;
            LabSound.Play(EffectAssets.Instance.grains, position, 0.5f);
        }
    }
}
