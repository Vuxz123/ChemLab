using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.client.api.core.game;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.core.game.hand
{
    /// <summary>
    /// Holds one tool at a time.
    /// </summary>
    public class PlayerHand
    {
        // Tools can touch each other
        private const float Touch = 0.05f;
        private const float QuarterTurn = 90;

        private readonly LayerMask _toolLayers;
        private readonly LayerMask _surfaceLayers;
        private readonly List<Collider> _colliders = new();

        public Transform Held { get; private set; }
        public bool IsEmpty => Held == null;

        public PlayerHand(LayerMask toolLayers, LayerMask surfaceLayers)
        {
            _toolLayers = toolLayers;
            _surfaceLayers = surfaceLayers;
        }

        /// <returns> The tool that this is a part of, null if it cannot be carried </returns>
        public Transform FindTool(GameObject target)
        {
            if ((_toolLayers & (1 << target.layer)) == 0) return null;
            return target.GetComponentInParent<IInteractable>()?.GetMainTransform();
        }

        /// <returns> The tool that the player looks at, or that is in the machine there </returns>
        public Transform FindTool(RaycastHit hit)
        {
            var tool = FindTool(hit.collider.gameObject);
            if (tool != null) return tool;
            var group = hit.collider.GetComponentInParent<SlotGroup>();
            return group == null ? null : group.FindTool(hit.point);
        }

        public bool TryTake(GameObject target)
        {
            return TryTake(FindTool(target));
        }

        public bool TryTake(RaycastHit hit)
        {
            return TryTake(FindTool(hit));
        }

        private bool TryTake(Transform tool)
        {
            if (!IsEmpty || tool == null) return false;

            var slot = ToolSlot.FindOf(tool);
            if (slot != null) slot.Release();
            tool.SetParent(null);
            Held = tool;
            //Note: the player looks through what is in the hand
            _colliders.Clear();
            _colliders.AddRange(tool.GetComponentsInChildren<Collider>().Where(collider => collider.enabled));
            _colliders.ForEach(collider => collider.enabled = false);
            return true;
        }

        /// <summary>
        /// Put the tool where the player looks: in a slot of a machine, or on a table.
        /// </summary>
        /// <param name="hit"> What the player looks at </param>
        /// <param name="yaw"> Where the player looks, in degrees </param>
        /// <param name="problem"> Why it cannot stand there </param>
        public bool TryPut(RaycastHit hit, float yaw, out string problem)
        {
            if (!TryFindPlace(hit, yaw, out var place, out problem)) return false;

            var slot = FindSlot(hit);
            if (slot != null)
            {
                slot.Put(Held);
                LetGo();
                return true;
            }

            Held.SetPositionAndRotation(place.position, place.rotation);
            var surface = hit.collider.GetComponentInParent<MovingSurface>();
            if (surface != null) Held.SetParent(surface.transform);
            LetGo();
            return true;
        }

        /// <summary>
        /// Find where the tool would stand if it was put down now.
        /// </summary>
        /// <param name="hit"> What the player looks at </param>
        /// <param name="yaw"> Where the player looks, in degrees </param>
        /// <param name="place"> Also known when something is in the way </param>
        /// <param name="problem"> Why it cannot stand there </param>
        public bool TryFindPlace(RaycastHit hit, float yaw, out Pose place, out string problem)
        {
            problem = null;
            place = Pose.identity;
            if (IsEmpty) return false;

            var slot = FindSlot(hit);
            if (slot != null)
            {
                place = new Pose(slot.transform.position, slot.transform.rotation);
                return true;
            }

            if (!DropSurface.IsSurface(hit, _surfaceLayers))
            {
                problem = "It cannot stand there";
                return false;
            }

            place = new Pose(hit.point, Quaternion.Euler(0, Mathf.Round(yaw / QuarterTurn) * QuarterTurn, 0));
            if (HasRoom(place.position, place.rotation)) return true;
            problem = "There is no room";
            return false;
        }

        /// <returns> Where the tool would go in the machine that the player looks at, null if nowhere </returns>
        public ToolSlot FindSlot(RaycastHit hit)
        {
            if (IsEmpty || hit.collider == null) return null;
            var group = hit.collider.GetComponentInParent<SlotGroup>();
            return group == null ? null : group.FindFree(Held, hit.point);
        }

        private bool HasRoom(Vector3 position, Quaternion rotation)
        {
            var bounds = ToolBox.GetBounds(Held);
            var half = bounds.extents - Vector3.one * Touch;
            half = Vector3.Max(half, Vector3.one * 0.01f);
            //Note: the furniture around counts too, but not the surface itself
            var center = position + rotation * bounds.center + Vector3.up * Touch;
            return !Physics.CheckBox(center, half, rotation, _toolLayers | _surfaceLayers);
        }

        private void LetGo()
        {
            foreach (var collider in _colliders.Where(collider => collider != null)) collider.enabled = true;
            _colliders.Clear();
            Held = null;
            Physics.SyncTransforms();
        }
    }
}
