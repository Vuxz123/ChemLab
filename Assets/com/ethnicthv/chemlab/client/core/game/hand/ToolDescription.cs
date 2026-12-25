using System.Linq;
using UnityEngine;
using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.game;
using com.ethnicthv.chemlab.client.game.find;
using com.ethnicthv.chemlab.client.game.label;

namespace com.ethnicthv.chemlab.client.core.game.hand
{
    public static class ToolDescription
    {
        /// <returns> What the player sees there and its state in the next lines, but not what is in it. Null if it is only furniture </returns>
        public static string Get(GameObject target)
        {
            var (name, state) = Describe(target);
            return string.IsNullOrEmpty(state) ? name : $"{name}\n{state}";
        }

        /// <returns> No name if it is only furniture, and no state if there is nothing to tell </returns>
        public static (string Name, string State) Describe(GameObject target)
        {
            if (target.GetComponentInParent<IInteractable>() is not Component tool) return DescribeDevice(target);
            if (target.layer != LayerMask.NameToLayer("Draggable")) return default;

            //Note: the player looks at the flask during a titration, not at the scale above it
            var lines = new[] { FindState(tool), DescribeOwner(((IInteractable)tool).GetMainTransform().parent) };
            return (GetName(tool), string.Join("\n", lines.Where(line => line != null)));
        }

        /// <returns> The state of what is in the hand, null if there is nothing to tell </returns>
        public static string DescribeHeld(Transform tool)
        {
            var held = tool == null ? null : tool.GetComponentInChildren<IInteractable>() as Component;
            var state = held == null ? null : FindState(held);
            return state == null ? null : $"{GetName(held)}: {state}";
        }

        private static (string, string) DescribeDevice(GameObject target)
        {
            var device = target.GetComponentInParent<IGauge>() as Component;
            return device == null ? default : (GetName(device), FindState(device));
        }

        // What it stands on
        private static string DescribeOwner(Transform place)
        {
            var owner = place == null ? null : place.GetComponentInParent<IGauge>() as Component;
            var state = owner == null ? null : FindState(owner);
            return state == null ? null : $"{GetName(owner)}: {state}";
        }

        private static string FindState(Component thing)
        {
            if (thing.TryGetComponent<IGauge>(out var gauge)) return gauge.GetReading();
            return thing.TryGetComponent<BottleBehaviour>(out var bottle) ? VesselReading.Get(bottle) : null;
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

        /// <returns> Also for a machine of the room, that cannot be taken </returns>
        public static string GetName(Component thing)
        {
            if (thing.GetComponentInParent<IInteractable>() is { } tool) return GetName(tool);
            var landmark = thing.GetComponentInParent<Landmark>();
            return landmark == null ? thing.name : landmark.Title;
        }
    }
}
