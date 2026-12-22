using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.api;
using com.ethnicthv.chemlab.engine.api.atom;
using com.ethnicthv.chemlab.engine.api.element;

namespace com.ethnicthv.chemlab.engine.formula
{
    /// <summary>
    /// Finds the rings where every atom shares its electrons, 4n+2 of them in total.
    /// </summary>
    internal class AromaticRingFinder
    {
        private readonly Dictionary<Atom, List<Bond>> _structure;
        private readonly HashSet<Atom> _aromaticAtoms = new();

        private AromaticRingFinder(Dictionary<Atom, List<Bond>> structure)
        {
            _structure = structure;
        }

        public static HashSet<List<Atom>> Find(Dictionary<Atom, List<Bond>> structure, List<List<Atom>> rings)
        {
            var finder = new AromaticRingFinder(structure);
            var aromaticRings = new HashSet<List<Atom>>();

            //Note: an aromatic ring can make the ones next to it aromatic, as they share a double bond
            bool found;
            do
            {
                found = false;
                foreach (var ring in rings.Where(ring => !aromaticRings.Contains(ring)))
                {
                    if (!finder.IsAromatic(ring)) continue;
                    finder._aromaticAtoms.UnionWith(ring);
                    aromaticRings.Add(ring);
                    found = true;
                }

                if (found) continue;

                //Note: in azulene no ring has 4n+2 electrons, but both of them together do
                foreach (var ring in rings.Where(ring => !aromaticRings.Contains(ring)))
                {
                    var other = rings.Find(other => other != ring && !aromaticRings.Contains(other) &&
                                                    other.Intersect(ring).Count() == 2 &&
                                                    finder.IsAromatic(ring.Union(other).ToList()));
                    if (other == null) continue;
                    finder._aromaticAtoms.UnionWith(ring);
                    finder._aromaticAtoms.UnionWith(other);
                    aromaticRings.Add(ring);
                    aromaticRings.Add(other);
                    found = true;
                    break;
                }
            } while (found);

            return aromaticRings;
        }

        private bool IsAromatic(List<Atom> atoms)
        {
            var electrons = 0;
            var hasDoubleBond = false;
            foreach (var atom in atoms)
            {
                var shared = CountSharedElectrons(atom, atoms);
                if (shared == null) return false;
                electrons += shared.Value;
                hasDoubleBond |= shared == 1;
            }

            return hasDoubleBond && electrons % 4 == 2;
        }

        /// <returns> null if the atom cannot be part of an aromatic ring </returns>
        private int? CountSharedElectrons(Atom atom, List<Atom> atoms)
        {
            var multipleBonds = _structure[atom].Where(bond => bond.GetBondType() != Bond.BondType.Single).ToList();
            if (multipleBonds.Count == 0) return CountFreeElectrons(atom);
            if (multipleBonds.Count > 1 || multipleBonds[0].GetBondType() != Bond.BondType.Double) return null;

            var other = multipleBonds[0].GetDestinationAtom();
            if (atoms.Contains(other)) return 1;
            return _aromaticAtoms.Contains(atom) && _aromaticAtoms.Contains(other) ? 1 : null;
        }

        /// <summary>
        /// The electrons an atom with single bonds can share: a free pair, or an empty place.
        /// </summary>
        private int? CountFreeElectrons(Atom atom)
        {
            var bondCount = _structure[atom].Count;
            return (atom.GetElement(), atom.FormalCharge, bondCount) switch
            {
                (Element.Carbon, -1, 3) => 2,
                (Element.Carbon, 1, 3) => 0,
                (Element.Nitrogen, 0, 3) => 2,
                (Element.Nitrogen, -1, 2) => 2,
                (Element.Oxygen or Element.Sulfur, 0, 2) => 2,
                _ => null
            };
        }
    }
}
