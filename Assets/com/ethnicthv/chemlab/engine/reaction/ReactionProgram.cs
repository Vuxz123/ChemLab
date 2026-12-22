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
        /// Changes when a reaction is registered, as older checks of a Mixture are outdated then.
        /// </summary>
        internal static int Version { get; private set; }

        private readonly List<IReaction> _reactions = new(); 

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