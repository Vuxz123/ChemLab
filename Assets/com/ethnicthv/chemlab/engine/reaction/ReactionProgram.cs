using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.api.molecule;
using com.ethnicthv.chemlab.engine.api.molecule.group;
using com.ethnicthv.chemlab.engine.api.reaction;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;
using com.ethnicthv.chemlab.engine.util;

namespace com.ethnicthv.chemlab.engine.reaction
{
    public class ReactionProgram
    {
        public static ReactionProgram Instance { get; } = new();
        
        /// <summary>
        /// Changes when a reaction is registered, as older checks of a Mixture are outdated then.
        /// </summary>
        internal static int Version { get; private set; }

        private readonly List<IReaction> _reactions = new(); 
        private readonly List<IWaterReactionSource> _waterReactionSources = new();

        /// <summary>
        /// Whether a reaction has to look at each Mixture again every time, on the main thread.
        /// </summary>
        public bool NeedsNewChecks { get; private set; }
        
        private ReactionProgram() { }
        
        public void RegisterReaction(IReaction reaction)
        {
            _reactions.Add(reaction);
            NeedsNewChecks |= reaction is not IContentReaction;
            OnRegistryChanged();
        }
        
        /// <summary>
        /// Add a kind of reaction that can go both ways in water. They are done in the order in which they were registered.
        /// </summary>
        public void RegisterReaction(IWaterReactionSource source)
        {
            _waterReactionSources.Add(source);
            OnRegistryChanged();
        }

        internal List<WaterReaction> FindWaterReactions(WaterReactionContext context)
        {
            return _waterReactionSources.SelectMany(source => source.FindReactions(context)).ToList();
        }

        internal static void OnRegistryChanged()
        {
            Version++;
        }

        public void CheckForReaction(ReactionContext context , in CustomList<IReactingReaction> results)
        {
            foreach (var reaction in _reactions)
            {
                if (reaction is INeedReactantGroups needReactantGroups)
                {
                    var reactantGroups = needReactantGroups.GetReactantGroups();
                    if (reactantGroups.Any(reactantGroup => !context.ContainsGroup(reactantGroup)))
                    {
                        continue;
                    }
                }

                reaction.CheckForReaction(context, results);
            }
        }
    }
}