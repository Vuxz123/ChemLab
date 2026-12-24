using System.Linq;
using UnityEngine;
using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.core.game;
using com.ethnicthv.chemlab.client.game.label;

namespace com.ethnicthv.chemlab.client.core.game.hand
{
    public static class ToolDescription
    {
        /// <returns> What the player sees there, but not what is in it, null if it is only furniture </returns>
        public static string Get(GameObject target)
        {
            var tool = target.GetComponentInParent<IInteractable>();
            if (tool == null || target.layer != LayerMask.NameToLayer("Draggable")) return null;

            var name = GetName(tool);
            if (((Component)tool).TryGetComponent<IGauge>(out var gauge)) return $"{name}, {gauge.GetReading()}";
            if (target.GetComponentInParent<IMixtureContainer>() == null) return name;
            //Note: the player looks at the flask during a titration, not at the scale above it
            var above = target.GetComponentInParent<IGauge>();
            return above == null ? name : $"{name} | {above.GetReading()}";
        }

        /// <returns> The texts of the labels that the player has stuck on the tool, or on the furniture there </returns>
        public static string GetLabels(GameObject target)
        {
            var labels = target.GetComponentInParent<IInteractable>() is Component tool
                ? Sticker.FindOn(tool).Where(label => label.IsFree)
                : new[] { Sticker.FindAt(target.GetComponent<Collider>(), PointerRaycast.GetRay()) }.Where(label => label != null);
            return string.Join("\n", labels.Select(label => label.Text));
        }

        /// <returns> The kind of the tool, after the name that the player gave it </returns>
        public static string GetName(IInteractable tool)
        {
            var name = tool.GetMainTransform().name;
            var named = ((Component)tool).GetComponentInParent<IHasName>()?.GetName();
            return string.IsNullOrEmpty(named) ? name : $"{named} ({name})";
        }
    }
}
