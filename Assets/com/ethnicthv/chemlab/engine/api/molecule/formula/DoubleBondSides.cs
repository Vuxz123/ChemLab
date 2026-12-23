using com.ethnicthv.chemlab.engine.api.atom;

namespace com.ethnicthv.chemlab.engine.api.molecule.formula
{
    /// <summary>
    /// A double bond does not turn, so what is bonded to its first atom is on the same side as what is bonded to its second
    /// one, or on the other side.
    /// </summary>
    public readonly struct DoubleBondSides
    {
        public readonly Atom First;
        public readonly Atom Second;

        /// <summary> Bonded to the first atom </summary>
        public readonly Atom FirstEnd;

        /// <summary> Bonded to the second atom </summary>
        public readonly Atom SecondEnd;

        public readonly bool IsSameSide;

        public DoubleBondSides(Atom first, Atom second, Atom firstEnd, Atom secondEnd, bool isSameSide)
        {
            First = first;
            Second = second;
            FirstEnd = firstEnd;
            SecondEnd = secondEnd;
            IsSameSide = isSameSide;
        }

        public DoubleBondSides Reverse() => new(Second, First, SecondEnd, FirstEnd, IsSameSide);
    }
}
