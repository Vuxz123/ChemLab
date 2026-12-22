using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.api.molecule;
using com.ethnicthv.chemlab.engine.api.molecule.group;
using com.ethnicthv.chemlab.engine.api.reaction;
using com.ethnicthv.chemlab.engine.molecule;
using com.ethnicthv.chemlab.engine.util;

namespace com.ethnicthv.chemlab.engine.reaction
{
    public class ReactionProgram
    {
        public static ReactionProgram Instance { get; } = new();
        
        /// <summary>
        /// Changes when a reaction or a group detector is registered, as older checks of a Mixture are outdated then.
        /// </summary>
        internal static int Version { get; private set; }

        private readonly List<IReaction> _reactions = new(); 

        public bool HasGeneratedReactions => _reactions.Count > 0;
        
        private ReactionProgram() { }
        
        public void RegisterReaction(IReaction reaction)
        {
            _reactions.Add(reaction);
            OnRegistryChanged();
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