using System.Collections.Generic;
using com.ethnicthv.chemlab.engine.api;
using com.ethnicthv.chemlab.engine.api.atom;

namespace com.ethnicthv.chemlab.engine.formula
{
    /// <summary>
    /// Finds the groups of bonded atoms of a structure, in the order of their first atoms.
    /// </summary>
    internal static class PartFinder
    {
        public static List<IReadOnlyList<Atom>> Find(Dictionary<Atom, List<Bond>> structure)
        {
            var parts = new List<IReadOnlyList<Atom>>();
            var found = new HashSet<Atom>();
            foreach (var start in structure.Keys)
            {
                if (!found.Add(start)) continue;

                var part = new List<Atom> { start };
                for (var i = 0; i < part.Count; i++)
                {
                    foreach (var bond in structure[part[i]])
                    {
                        if (found.Add(bond.GetDestinationAtom())) part.Add(bond.GetDestinationAtom());
                    }
                }

                parts.Add(part);
            }

            return parts;
        }
    }
}
