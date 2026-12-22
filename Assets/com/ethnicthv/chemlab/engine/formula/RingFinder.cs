using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.api;
using com.ethnicthv.chemlab.engine.api.atom;
using com.ethnicthv.chemlab.engine.api.element;
using com.ethnicthv.chemlab.engine.api.molecule.formula;

namespace com.ethnicthv.chemlab.engine.formula
{
    /// <summary>
    /// Finds the smallest rings that describe all the rings of a structure: 2 for naphthalene, not the one around both.
    /// </summary>
    public class RingFinder
    {
        private readonly Dictionary<Atom, List<Bond>> _structure;

        // The atoms that are left without the chains, with their neighbors and bonds given by index
        private readonly List<Atom> _atoms;
        private readonly List<int>[] _neighbors;
        private readonly Dictionary<(int, int), int> _bonds = new();

        private RingFinder(Dictionary<Atom, List<Bond>> structure)
        {
            _structure = structure;
            _atoms = RemoveChains();

            var indices = new Dictionary<Atom, int>();
            foreach (var atom in _atoms) indices.Add(atom, indices.Count);

            _neighbors = new List<int>[_atoms.Count];
            for (var i = 0; i < _atoms.Count; i++)
            {
                _neighbors[i] = structure[_atoms[i]].Select(bond => bond.GetDestinationAtom())
                    .Where(indices.ContainsKey).Select(atom => indices[atom]).OrderBy(index => index).ToList();
                foreach (var neighbor in _neighbors[i].Where(neighbor => neighbor > i))
                {
                    _bonds.Add((i, neighbor), _bonds.Count);
                }
            }
        }

        public static IReadOnlyList<Ring> Find(Dictionary<Atom, List<Bond>> structure)
        {
            var finder = new RingFinder(structure);
            return finder._atoms.Count == 0 ? Array.Empty<Ring>() : finder.FindRings();
        }

        /// <summary>
        /// Remove the atoms at the end of a chain until there is none, which leaves nothing if there is no ring.
        /// </summary>
        private List<Atom> RemoveChains()
        {
            var bondCounts = _structure.ToDictionary(entry => entry.Key, entry => entry.Value.Count);
            var ends = new Stack<Atom>(_structure.Keys.Where(atom => bondCounts[atom] <= 1));
            while (ends.TryPop(out var end))
            {
                if (!bondCounts.Remove(end)) continue;
                foreach (var neighbor in _structure[end].Select(bond => bond.GetDestinationAtom()))
                {
                    if (!bondCounts.ContainsKey(neighbor)) continue;
                    if (--bondCounts[neighbor] <= 1) ends.Push(neighbor);
                }
            }

            return _structure.Keys.Where(bondCounts.ContainsKey).ToList();
        }

        private List<Ring> FindRings()
        {
            var candidates = new List<List<int>>();
            var partCount = 0;
            for (var i = 0; i < _atoms.Count; i++)
            {
                var parents = FindShortestPaths(i);
                //Note: count each separate part once, by its first atom
                if (Array.FindIndex(parents, parent => parent != Unreached) == i) partCount++;
                candidates.AddRange(_bonds.Keys.Select(bond => FindRingThrough(bond, parents)).Where(ring => ring != null));
            }

            var ringCount = _bonds.Count - _atoms.Count + partCount;
            var rings = new List<List<int>>();
            var knownRings = new Dictionary<int, bool[]>();
            foreach (var candidate in candidates.OrderBy(ring => ring.Count))
            {
                if (rings.Count == ringCount) break;
                if (IsNew(candidate, knownRings)) rings.Add(StartWithTheFirstAtom(candidate));
            }

            return rings.OrderBy(ring => ring[0]).Select(ring => ring.Select(index => _atoms[index]).ToList())
                .Select(atoms => new Ring(atoms, IsAromatic(atoms))).ToList();
        }

        private const int Unreached = -1;

        /// <returns> The previous atom on the way from the start to each atom, the start itself for the start </returns>
        private int[] FindShortestPaths(int start)
        {
            var parents = Enumerable.Repeat(Unreached, _atoms.Count).ToArray();
            parents[start] = start;
            var queue = new Queue<int>();
            queue.Enqueue(start);
            while (queue.TryDequeue(out var atom))
            {
                foreach (var neighbor in _neighbors[atom].Where(neighbor => parents[neighbor] == Unreached))
                {
                    parents[neighbor] = atom;
                    queue.Enqueue(neighbor);
                }
            }

            return parents;
        }

        /// <summary>
        /// The ring made of a bond and the shortest paths from both of its atoms to the start.
        /// </summary>
        private static List<int> FindRingThrough((int, int) bond, int[] parents)
        {
            var (first, second) = bond;
            if (parents[first] == Unreached) return null;

            var firstPath = GetPath(first, parents);
            var secondPath = GetPath(second, parents);
            if (firstPath.Count + secondPath.Count < 4) return null;

            //Note: only the start can be on both paths
            secondPath.RemoveAt(secondPath.Count - 1);
            if (firstPath.Intersect(secondPath).Any()) return null;

            secondPath.Reverse();
            firstPath.AddRange(secondPath);
            return firstPath;
        }

        private static List<int> GetPath(int atom, int[] parents)
        {
            var path = new List<int> { atom };
            while (parents[atom] != atom)
            {
                atom = parents[atom];
                path.Add(atom);
            }

            return path;
        }

        /// <summary>
        /// Whether the ring is more than a combination of the known ones. If so, it becomes a known one.
        /// </summary>
        private bool IsNew(List<int> ring, Dictionary<int, bool[]> knownRings)
        {
            var bonds = new bool[_bonds.Count];
            for (var i = 0; i < ring.Count; i++)
            {
                var atom = ring[i];
                var next = ring[(i + 1) % ring.Count];
                bonds[_bonds[(Math.Min(atom, next), Math.Max(atom, next))]] = true;
            }

            for (var i = 0; i < bonds.Length; i++)
            {
                if (!bonds[i]) continue;
                if (!knownRings.TryGetValue(i, out var known))
                {
                    knownRings.Add(i, bonds);
                    return true;
                }

                for (var j = i; j < bonds.Length; j++) bonds[j] ^= known[j];
            }

            return false;
        }

        private static List<int> StartWithTheFirstAtom(List<int> ring)
        {
            var start = ring.IndexOf(ring.Min());
            var next = ring[(start + 1) % ring.Count];
            var previous = ring[(start + ring.Count - 1) % ring.Count];
            var direction = next < previous ? 1 : ring.Count - 1;
            return ring.Select((_, i) => ring[(start + direction * i) % ring.Count]).ToList();
        }

        /// <summary>
        /// Six carbons with a double bond on every second side.
        /// </summary>
        private bool IsAromatic(List<Atom> atoms)
        {
            if (atoms.Count != 6 || atoms.Any(atom => atom.GetElement() != Element.Carbon)) return false;

            var bondTypes = atoms.Select((atom, i) => _structure[atom]
                .First(bond => bond.GetDestinationAtom() == atoms[(i + 1) % 6]).GetBondType()).ToList();

            return bondTypes.All(bondType => bondType is Bond.BondType.Single or Bond.BondType.Double) &&
                   !bondTypes.Where((bondType, i) => bondType == bondTypes[(i + 1) % 6]).Any();
        }
    }
}
