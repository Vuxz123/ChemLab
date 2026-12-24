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

        /// <summary>
        /// With solid salts, see <see cref="AmmoniaReactions"/> and <see cref="AmphotericReactions"/>
        /// </summary>
        public readonly List<Equilibrium> ComplexReactions;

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
            WaterReactions = RedoxReactions.FindAll(Salts, fluids.Keys, solids.Keys)
                .Concat(AcidGasReactions.FindAll(Salts, fluids.Keys, solids.Keys))
                .Concat(ChlorineReaction.FindAll(fluids.Keys)).ToList();
            Complexes = MetalComplex.FindAll(fluids.Keys);
            //Note: a complex can give ammonia, even if there is none yet
            Acids = AcidFamily.FindAll(Complexes.Count == 0 ? fluids.Keys : fluids.Keys.Append(Molecules.Ammonia).ToList());
            ComplexReactions = AmmoniaReactions.FindAll(Salts, fluids.Keys, solids.Keys)
                .Concat(AmphotericReactions.FindAll(fluids.Keys, solids.Keys)).ToList();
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
