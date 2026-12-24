using com.ethnicthv.chemlab.client.api.core.game;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.core.game.hand
{
    public static class ToolDescription
    {
        /// <returns> What the player sees there, null if it is only furniture </returns>
        public static string Get(GameObject target)
        {
            var tool = target.GetComponentInParent<IInteractable>();
            if (tool == null || target.layer != LayerMask.NameToLayer("Draggable")) return null;

            var name = tool.GetMainTransform().name;
            var named = target.GetComponentInParent<IHasName>()?.GetName();
            if (!string.IsNullOrEmpty(named)) name = $"{named} ({name})";
            if (((Component)tool).TryGetComponent<IGauge>(out var gauge)) return $"{name}, {gauge.GetReading()}";
            var liquid = target.GetComponentInParent<IMixtureContainer>();
            if (liquid == null) return name;
            var content = liquid.IsEmpty() ? $"{name}, empty" : $"{name}, {FormatVolume(liquid.GetVolume())} of {FormatVolume(liquid.GetMaxVolume())}";
            //Note: the player looks at the flask during a titration, not at the scale above it
            var above = target.GetComponentInParent<IGauge>();
            return above == null ? content : $"{content} | {above.GetReading()}";
        }

        private static string FormatVolume(float liters)
        {
            var milliliters = 1000 * liters;
            return milliliters < 20 ? $"{milliliters:0.0} mL" : $"{milliliters:0} mL";
        }
    }
}
