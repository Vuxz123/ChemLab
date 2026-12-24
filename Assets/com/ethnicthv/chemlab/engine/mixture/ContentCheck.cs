using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.api.molecule.group;
using com.ethnicthv.chemlab.engine.api.reaction;
using com.ethnicthv.chemlab.engine.molecule;
using com.ethnicthv.chemlab.engine.reaction;

namespace com.ethnicthv.chemlab.engine.mixture
{
    /// <summary>
    /// The groups and the possible reactions of a list of Molecules. It never changes once created, so Mixtures can
    /// share it, even between threads.
    /// </summary>
    internal sealed class ContentCheck
    {
        public readonly Dictionary<MoleculeGroup, List<Molecule>> Groups;
        public readonly List<IReactingReaction> Reactions;

        /// <summary> The salts that are there or that the ions could make, the least soluble first </summary>
        public readonly List<Equilibrium> Salts;

        public readonly List<Equilibrium> SaltExchanges;
        public readonly List<WaterReaction> WaterReactions;
        public readonly List<AcidFamily> Acids;
        public readonly List<MetalComplex> Complexes;

        /// <summary> The ones that are as fast as salts dissolve, see <see cref="WaterReaction.HasSpeed"/> </summary>
        public readonly List<Equilibrium> FastReactions;

        /// <summary> The ones that need the oxygen of the air </summary>
        public readonly List<AirReaction> AirReactions;

        private readonly Molecule[] _fluids;
        private readonly Molecule[] _solids;
        private readonly int _version;

        public ContentCheck(Dictionary<Molecule, float> fluids, Dictionary<Molecule, float> solids,
            Dictionary<MoleculeGroup, List<Molecule>> groups, List<IReactingReaction> reactions)
        {
            Groups = groups;
            Reactions = reactions;
            Salts = SaltEquilibria.FindDissolutions(fluids.Keys, solids.Keys);
            SaltExchanges = SaltEquilibria.FindExchanges(Salts);
            var waterReactions = ReactionProgram.Instance.FindWaterReactions(new WaterReactionContext(fluids.Keys, solids.Keys, Salts));
            WaterReactions = waterReactions.Where(reaction => reaction.HasSpeed).ToList();
            FastReactions = waterReactions.Where(reaction => !reaction.HasSpeed).Select(reaction => reaction.Equilibrium).ToList();
            Complexes = MetalComplex.FindAll(fluids.Keys);
            //Note: a complex can give ammonia, even if there is none yet. The same for the reactions: hydrogen chloride has to
            //dissolve as soon as it is made, or it would leave as a gas
            var acids = new HashSet<Molecule>(fluids.Keys);
            if (Complexes.Count > 0) acids.Add(Molecules.Ammonia);
            foreach (var reaction in reactions) acids.UnionWith(reaction.GetProducts());
            Acids = AcidFamily.FindAll(acids);
            AirReactions = AirReaction.FindAll(fluids.Keys, solids.Keys);
            _fluids = GetKeys(fluids);
            _solids = GetKeys(solids);
            _version = ReactionProgram.Version;
        }

        public bool IsFor(Dictionary<Molecule, float> fluids, Dictionary<Molecule, float> solids)
        {
            return _version == ReactionProgram.Version && HasKeys(fluids, _fluids) && HasKeys(solids, _solids);
        }

        private static Molecule[] GetKeys(Dictionary<Molecule, float> content)
        {
            var keys = new Molecule[content.Count];
            content.Keys.CopyTo(keys, 0);
            return keys;
        }

        //Note: the order matters too, as it decides the order of the reactions
        private static bool HasKeys(Dictionary<Molecule, float> content, Molecule[] keys)
        {
            if (content.Count != keys.Length) return false;

            var i = 0;
            foreach (var molecule in content.Keys)
            {
                if (keys[i++] != molecule) return false;
            }

            return true;
        }
    }
}
