using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.core.game.hand;
using com.ethnicthv.chemlab.client.game.find;
using UnityEngine;
using Object = UnityEngine.Object;

namespace com.ethnicthv.chemlab.client.game.reaction
{
    /// <summary>
    /// A place in the laboratory where something reacts, or did until a moment ago.
    /// </summary>
    public class ReactionSpot
    {
        public string Name { get; }
        public Component Owner { get; }
        public ReactionLog Reactions { get; }

        // In meters
        public float Distance { get; }

        private ReactionSpot(Component owner, IReactionSource source, Vector3 player)
        {
            var tool = owner.GetComponent<IInteractable>();
            Name = ToolDescription.GetName(tool);
            Owner = owner;
            Reactions = source.Reactions;
            Distance = FoundItem.GetDistance(tool.GetMainTransform(), player);
        }

        /// <param name="player"> Where the player is </param>
        /// <returns> The ones that still react first, then the nearest ones </returns>
        public static List<ReactionSpot> FindAll(Vector3 player)
        {
            return Object.FindObjectsByType<MonoBehaviour>()
                .Where(part => part is IReactionSource source && source.Reactions.Entries.Count > 0)
                .Select(part => new ReactionSpot(part, (IReactionSource)part, player))
                .OrderBy(spot => spot.Reactions.Entries[0].Age).ThenBy(spot => spot.Distance).ToList();
        }

        //Note: what reacts would tell what is in the vessel
        /// <returns> As "20 s ago, 1.2 m" </returns>
        public string Describe()
        {
            var entry = Reactions.Entries[0];
            return FormattableString.Invariant($"{(entry.IsRunning ? "reacting now" : $"{entry.Age:0} s ago")}, {Distance:0.0} m");
        }
    }
}
