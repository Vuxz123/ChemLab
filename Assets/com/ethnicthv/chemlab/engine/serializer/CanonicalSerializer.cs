using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.api;
using com.ethnicthv.chemlab.engine.api.atom;
using com.ethnicthv.chemlab.engine.api.molecule.formula;

namespace com.ethnicthv.chemlab.engine.serializer
{
    /// <summary>
    /// Writes a structure always in the same way, whatever the order of its atoms and the place of the double
    /// bonds in its aromatic rings.
    /// The atoms are ranked by what they are, then by the ranks of their neighbors until nothing changes. When atoms still
    /// have the same rank, each of them is tried as the first one, and the first code in alphabetical order is kept.
    /// </summary>
    public class CanonicalSerializer
    {
        // Other than the values of BondType. A double bond can have a letter, see Formula.FindSides
        private const int SharedBond = 0;
        private const int FirstBondWithLetter = 5;
        private const string Letters = "ez";

        private readonly List<Atom> _atoms;
        private readonly bool[] _inRing;
        private readonly bool[] _hasSharedDoubleBond;
        private readonly List<(int Atom, int BondType)>[] _neighbors;
        private readonly IReadOnlyDictionary<(Atom, Atom), char> _letters;
        private readonly Atom _start;
        private string _bestCode;

        private CanonicalSerializer(Dictionary<Atom, List<Bond>> structure, IReadOnlyList<Ring> rings,
            IReadOnlyDictionary<(Atom, Atom), char> letters, Atom start)
        {
            _start = start;
            _letters = letters;
            _atoms = structure.Keys.ToList();
            var indices = new Dictionary<Atom, int>();
            foreach (var atom in _atoms) indices.Add(atom, indices.Count);

            var sharedBonds = new HashSet<(Atom, Atom)>();
            foreach (var atoms in rings.Where(ring => ring.IsAromatic).Select(ring => ring.Atoms))
            {
                for (var i = 0; i < atoms.Count; i++)
                {
                    var next = atoms[(i + 1) % atoms.Count];
                    sharedBonds.Add((atoms[i], next));
                    sharedBonds.Add((next, atoms[i]));
                }
            }

            var ringAtoms = new HashSet<Atom>(rings.SelectMany(ring => ring.Atoms));
            _inRing = _atoms.Select(ringAtoms.Contains).ToArray();
            _hasSharedDoubleBond = _atoms.Select(atom => structure[atom].Any(bond =>
                bond.GetBondType() == Bond.BondType.Double &&
                sharedBonds.Contains((atom, bond.GetDestinationAtom())))).ToArray();
            _neighbors = _atoms.Select(atom => structure[atom].Select(bond =>
                (indices[bond.GetDestinationAtom()], GetBondKind(atom, bond))).ToList()).ToArray();

            int GetBondKind(Atom atom, Bond bond)
            {
                var ends = (atom, bond.GetDestinationAtom());
                if (sharedBonds.Contains(ends)) return SharedBond;
                return letters.TryGetValue(ends, out var letter)
                    ? FirstBondWithLetter + Letters.IndexOf(letter)
                    : (int)bond.GetBondType();
            }
        }

        /// <param name="structure"> The atoms and bonds to write </param>
        /// <param name="rings"> The rings of the structure </param>
        /// <param name="letters"> What to write after some of the double bonds </param>
        /// <param name="start"> The first atom of the code, null to choose it </param>
        public static string Serialize(Dictionary<Atom, List<Bond>> structure, IReadOnlyList<Ring> rings,
            IReadOnlyDictionary<(Atom, Atom), char> letters, Atom start = null)
        {
            var serializer = new CanonicalSerializer(structure, rings, letters, start);
            serializer.Search(serializer.Refine(serializer.GetFirstRanks()));
            return serializer._bestCode;
        }

        /// <summary>
        /// By what the atoms are. The ends of the chains come first, so a code starts with one if there is any.
        /// </summary>
        private int[] GetFirstRanks()
        {
            return Rank(_atoms.Select((atom, i) => new[]
            {
                atom == _start ? 0 : 1, _neighbors[i].Count, _inRing[i] ? 1 : 0, (int)atom.GetElement(), atom.RGroupNumber,
                BitConverter.SingleToInt32Bits(atom.FormalCharge), _hasSharedDoubleBond[i] ? 1 : 0,
                atom.HasSingleElectron ? 1 : 0
            }).ToArray());
        }

        private int[] Refine(int[] ranks)
        {
            while (true)
            {
                var refined = Rank(ranks.Select((rank, i) => _neighbors[i]
                    .Select(neighbor => ranks[neighbor.Atom] * 8 + neighbor.BondType)
                    .OrderBy(key => key).Prepend(rank).ToArray()).ToArray());
                if (refined.SequenceEqual(ranks)) return ranks;
                ranks = refined;
            }
        }

        /// <returns> For each atom, how many atoms have a smaller key </returns>
        private static int[] Rank(int[][] keys)
        {
            var order = Enumerable.Range(0, keys.Length).ToArray();
            Array.Sort(order, (first, second) => Compare(keys[first], keys[second]));

            var ranks = new int[keys.Length];
            for (var i = 1; i < order.Length; i++)
            {
                ranks[order[i]] = Compare(keys[order[i - 1]], keys[order[i]]) == 0 ? ranks[order[i - 1]] : i;
            }

            return ranks;
        }

        private static int Compare(int[] first, int[] second)
        {
            for (var i = 0; i < first.Length && i < second.Length; i++)
            {
                if (first[i] != second[i]) return first[i].CompareTo(second[i]);
            }

            return first.Length.CompareTo(second.Length);
        }

        private void Search(int[] ranks)
        {
            var ties = Enumerable.Range(0, ranks.Length).GroupBy(i => ranks[i]).Where(group => group.Count() > 1)
                .OrderBy(group => group.Key).ToList();
            if (ties.Count == 0)
            {
                var code = Write(ranks);
                if (_bestCode == null || string.CompareOrdinal(code, _bestCode) < 0) _bestCode = code;
                return;
            }

            //Note: when no ring atom is tied, the tied atoms are the same branch twice, so any order gives the same code
            var ringTie = ties.Find(group => _inRing[group.First()]);
            foreach (var first in ringTie ?? ties[0].Take(1))
            {
                var newRanks = ranks.Select((rank, i) => rank == ranks[first] && i != first ? rank + 1 : rank).ToArray();
                Search(Refine(newRanks));
            }
        }

        private string Write(int[] ranks)
        {
            var order = Enumerable.Range(0, ranks.Length).OrderBy(i => ranks[i]).ToList();
            var partners = new Dictionary<int, int>();
            if (!PlaceDoubleBonds(order, ranks, partners)) throw new Exception("The double bonds of a ring do not fit");

            var structure = new Dictionary<Atom, List<Bond>>();
            foreach (var i in order)
            {
                structure.Add(_atoms[i], _neighbors[i].OrderByDescending(IsShortBranch).ThenBy(neighbor => ranks[neighbor.Atom]).Select(neighbor =>
                    new Bond(_atoms[i], _atoms[neighbor.Atom], GetBondType(i, neighbor, partners))).ToList());
            }

            return RingSerializer.Serialize(structure, _letters);
        }

        /// <summary>
        /// Written before the others, as the last one continues the chain: CC(=O)O, not CC=(O)O.
        /// </summary>
        private bool IsShortBranch((int Atom, int BondType) neighbor)
        {
            return _neighbors[neighbor.Atom].Count == 1 && neighbor.BondType > (int)Bond.BondType.Single;
        }

        private static Bond.BondType GetBondType(int atom, (int Atom, int BondType) neighbor,
            Dictionary<int, int> partners)
        {
            if (neighbor.BondType >= FirstBondWithLetter) return Bond.BondType.Double;
            if (neighbor.BondType != SharedBond) return (Bond.BondType)neighbor.BondType;
            return partners.TryGetValue(atom, out var partner) && partner == neighbor.Atom
                ? Bond.BondType.Double
                : Bond.BondType.Single;
        }

        /// <summary>
        /// Give each atom with a double bond in an aromatic ring another one to share it with.
        /// </summary>
        private bool PlaceDoubleBonds(List<int> order, int[] ranks, Dictionary<int, int> partners)
        {
            var next = order.FindIndex(i => _hasSharedDoubleBond[i] && !partners.ContainsKey(i));
            if (next < 0) return true;

            var atom = order[next];
            foreach (var (other, _) in _neighbors[atom]
                         .Where(neighbor => neighbor.BondType == SharedBond && _hasSharedDoubleBond[neighbor.Atom] &&
                                            !partners.ContainsKey(neighbor.Atom))
                         .OrderBy(neighbor => ranks[neighbor.Atom]))
            {
                partners[atom] = other;
                partners[other] = atom;
                if (PlaceDoubleBonds(order, ranks, partners)) return true;
                partners.Remove(atom);
                partners.Remove(other);
            }

            return false;
        }
    }
}
