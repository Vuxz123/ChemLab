using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.core.game.hand;
using com.ethnicthv.chemlab.client.game.room;
using UnityEngine;
using Object = UnityEngine.Object;

namespace com.ethnicthv.chemlab.client.game.find
{
    /// <summary>
    /// A kind of thing in the laboratory that can be searched for, and where the nearest one is.
    /// </summary>
    public class FoundItem
    {
        private const float UnitsPerMeter = 15;

        public string Name { get; }

        /// <summary> Null if it is not a substance </summary>
        public string Formula { get; }

        public Transform Place { get; }
        public bool CanBeTaken { get; }

        // In meters
        public float Distance { get; private set; }
        public int Count { get; private set; } = 1;

        public FoundItem(string name, string formula, Transform place, bool canBeTaken)
        {
            Name = name;
            Formula = formula;
            Place = place;
            CanBeTaken = canBeTaken;
        }

        /// <param name="player"> Where the player is </param>
        /// <param name="held"> What does not have to be found, because it is in the hand </param>
        public static List<FoundItem> FindAll(Vector3 player, Transform held)
        {
            var tools = Object.FindObjectsByType<MonoBehaviour>()
                .Where(part => part is IInteractable && part.gameObject.layer == LayerMask.NameToLayer("Draggable"))
                .Cast<IInteractable>()
                .Where(tool => tool.GetMainTransform() != held)
                .GroupBy(tool => tool.GetMainTransform()).Select(parts => Create(parts.First()));
            var landmarks = Object.FindObjectsByType<Landmark>()
                .Select(landmark => new FoundItem(landmark.Title, null, landmark.transform, false));
            return KeepNearest(tools.Concat(landmarks), player);
        }

        private static FoundItem Create(IInteractable tool)
        {
            var formula = tool is SubstanceJar jar ? jar.Formula : null;
            return new FoundItem(ToolDescription.GetName(tool), formula, tool.GetMainTransform(), true);
        }

        /// <summary>
        /// Keep one of each name, sorted by name.
        /// </summary>
        public static List<FoundItem> KeepNearest(IEnumerable<FoundItem> items, Vector3 player)
        {
            var kinds = new List<FoundItem>();
            foreach (var same in items.GroupBy(item => item.Name))
            {
                var nearest = same.OrderBy(item => GetDistance(item.Place, player)).First();
                nearest.Distance = GetDistance(nearest.Place, player);
                nearest.Count = same.Count();
                kinds.Add(nearest);
            }

            return kinds.OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase).ToList();
        }

        public static float GetDistance(Transform place, Vector3 player)
        {
            return Vector3.Distance(place.position, player) / UnitsPerMeter;
        }
    }
}
