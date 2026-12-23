using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.api;
using com.ethnicthv.chemlab.engine.api.atom;
using com.ethnicthv.chemlab.engine.api.molecule.formula;

namespace com.ethnicthv.chemlab.engine.formula
{
    /// <summary>
    /// The cis and trans isomers. They are written as Z and E: "linear:CC=zCC" is cis-2-butene, "linear:CC=eCC" is
    /// trans-2-butene and "linear:CC=CC" does not tell which one it is.
    /// </summary>
    public partial class Formula
    {
        private const char SameSide = 'z';
        private const char OtherSide = 'e';

        // Longer branches than this one are not compared
        private const int MaxBranchLength = 12;

        // The ones of other formulas can be there too, or of bonds that changed since
        private readonly List<DoubleBondSides> _sides = new();

        public DoubleBondSides? FindSides(Atom first, Atom second)
        {
            foreach (var sides in _sides)
            {
                if (!IsStillThere(sides)) continue;
                if (sides.First == first && sides.Second == second) return sides;
                if (sides.First == second && sides.Second == first) return sides.Reverse();
            }

            return null;
        }

        private bool IsStillThere(DoubleBondSides sides)
        {
            return HasBond(sides.First, sides.Second, Bond.BondType.Double) && HasBond(sides.First, sides.FirstEnd) &&
                   HasBond(sides.Second, sides.SecondEnd) &&
                   !GetRings().Any(ring => ring.Atoms.Contains(sides.First) && ring.Atoms.Contains(sides.Second));
        }

        private bool HasBond(Atom first, Atom second, Bond.BondType? type = null)
        {
            return _structure.TryGetValue(first, out var bonds) && bonds.Any(bond =>
                bond.GetDestinationAtom() == second && (type == null || bond.GetBondType() == type));
        }

        /// <summary>
        /// Remember what was read, once all of the atoms are there.
        /// </summary>
        private void SetSides(IEnumerable<(Atom First, Atom Second, char Side)> marks)
        {
            foreach (var (first, second, side) in marks)
            {
                var (firstEnd, secondEnd) = (FindFirstEnd(first, second), FindFirstEnd(second, first));
                //Note: with two equal ends, both sides are the same molecule
                if (firstEnd == null || secondEnd == null) continue;
                _sides.Add(new DoubleBondSides(first, second, firstEnd, secondEnd, side == SameSide));
            }

            _optimumFrownsCode = null;
        }

        /// <summary>
        /// The letter of each double bond that has one, in both directions.
        /// </summary>
        private Dictionary<(Atom, Atom), char> GetSideLetters()
        {
            var letters = new Dictionary<(Atom, Atom), char>();
            foreach (var sides in _sides)
            {
                if (!IsStillThere(sides)) continue;

                var (firstEnd, secondEnd) = (FindFirstEnd(sides.First, sides.Second), FindFirstEnd(sides.Second, sides.First));
                if (firstEnd == null || secondEnd == null) continue;

                //Note: another end can come first since it was read
                var isSameSide = sides.IsSameSide ^ (firstEnd != sides.FirstEnd) ^ (secondEnd != sides.SecondEnd);
                letters[(sides.First, sides.Second)] = letters[(sides.Second, sides.First)] =
                    isSameSide ? SameSide : OtherSide;
            }

            return letters;
        }

        /// <summary>
        /// Of the ends at one side of a double bond, the one with the heaviest atoms next to it, as in the rules of Cahn,
        /// Ingold and Prelog.
        /// </summary>
        /// <returns> null if there is none, or if they are equal </returns>
        private Atom FindFirstEnd(Atom atom, Atom other)
        {
            var ends = _structure[atom].Select(bond => bond.GetDestinationAtom()).Where(end => end != other).ToList();
            if (ends.Count is 0 or > 2) return null;
            if (ends.Count == 1) return ends[0];

            var order = CompareBranches(ends[0], ends[1], atom);
            return order == 0 ? null : order > 0 ? ends[0] : ends[1];
        }

        private int CompareBranches(Atom first, Atom second, Atom root)
        {
            var (firstAtoms, secondAtoms) = (new List<(Atom, Atom)> { (first, root) }, new List<(Atom, Atom)> { (second, root) });
            var order = ((int)first.GetElement()).CompareTo((int)second.GetElement());
            for (var i = 0; order == 0 && i < MaxBranchLength && firstAtoms.Count + secondAtoms.Count > 0; i++)
            {
                order = Compare(GoOn(ref firstAtoms), GoOn(ref secondAtoms));
            }

            return order;
        }

        /// <summary>
        /// The next atoms of a branch, the heaviest first. A double bond counts its atom twice.
        /// </summary>
        private List<int> GoOn(ref List<(Atom Atom, Atom Previous)> atoms)
        {
            var elements = new List<int>();
            var next = new List<(Atom, Atom)>();
            foreach (var (atom, previous) in atoms)
            {
                foreach (var bond in _structure[atom])
                {
                    var other = bond.GetDestinationAtom();
                    var isBack = other == previous;
                    var times = bond.GetBondType() == Bond.BondType.Aromatic ? 1 : (int)bond.GetBondType();
                    elements.AddRange(Enumerable.Repeat((int)other.GetElement(), isBack ? times - 1 : times));
                    if (!isBack) next.Add((other, atom));
                }
            }

            atoms = next;
            elements.Sort((first, second) => second.CompareTo(first));
            return elements;
        }

        private static int Compare(List<int> first, List<int> second)
        {
            for (var i = 0; i < first.Count && i < second.Count; i++)
            {
                if (first[i] != second[i]) return first[i].CompareTo(second[i]);
            }

            return first.Count.CompareTo(second.Count);
        }
    }
}
