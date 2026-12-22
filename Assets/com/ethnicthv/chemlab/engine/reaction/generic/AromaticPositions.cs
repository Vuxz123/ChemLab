using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.api;
using com.ethnicthv.chemlab.engine.api.atom;
using com.ethnicthv.chemlab.engine.api.element;
using com.ethnicthv.chemlab.engine.api.molecule.formula;

namespace com.ethnicthv.chemlab.engine.reaction.generic
{
    /// <summary>
    /// Finds the hydrogens of the benzene rings of a molecule that a new group can replace, and how easily.
    /// The groups already on the ring decide it: some make the positions next to and opposite of them react faster,
    /// others slow down the whole ring, least at the positions between these.
    /// </summary>
    internal class AromaticPositions
    {
        /// <summary>
        /// A hydrogen, and how much it changes the activation energy in kJ/mol compared to benzene.
        /// It is very reactive next to or opposite of a group like the OH of phenol.
        /// </summary>
        public readonly struct Position
        {
            public readonly Atom Hydrogen;
            public readonly float EnergyChange;
            public readonly bool IsVeryReactive;

            public Position(Atom hydrogen, float energyChange, bool isVeryReactive)
            {
                Hydrogen = hydrogen;
                EnergyChange = energyChange;
                IsVeryReactive = isVeryReactive;
            }
        }

        // The energy changes by the distance in the ring: next to the group, one further, and opposite.
        // The order is the one of the measured nitration rates, but the differences are smaller: with the real ones, some
        // reactions would end in a moment and others would take years
        private static readonly float[] NoEffect = { 0, 0, 0 };
        private static readonly float[] StrongDonor = { -15, -3, -15 };
        private static readonly float[] Donor = { -12, -2, -12 };
        private static readonly float[] WeakDonor = { -9, -3, -9 };
        private static readonly float[] Halogen = { 5, 12, 5 };
        private static readonly float[] Acceptor = { 22, 15, 22 };
        private static readonly float[] FusedRing = { -15, 0, -10 };

        // A position with a higher energy than the best one by this much gives almost no product
        private const float NegligibleDifference = 6;

        private readonly IFormula _formula;
        private readonly List<Ring> _aromaticRings;

        private AromaticPositions(IFormula formula)
        {
            _formula = formula;
            _aromaticRings = formula.GetRings().Where(ring => ring.IsAromatic).ToList();
        }

        public static List<Position> Find(IFormula formula)
        {
            var finder = new AromaticPositions(formula);
            var positions = finder._aromaticRings.Where(IsBenzene).SelectMany(finder.FindInRing).ToList();
            if (positions.Count == 0) return positions;

            var lowest = positions.Min(position => position.EnergyChange);
            return positions.Where(position => position.EnergyChange < lowest + NegligibleDifference).ToList();
        }

        private static bool IsBenzene(Ring ring)
        {
            return ring.Atoms.Count == 6 &&
                   ring.Atoms.All(atom => atom.GetElement() == Element.Carbon && atom.FormalCharge == 0);
        }

        private IEnumerable<Position> FindInRing(Ring ring)
        {
            var effects = ring.Atoms.Select(atom => GetEffect(ring, atom)).ToList();
            //Note: a strong donor outweighs halogens, so phenol takes three bromines at once
            if (effects.Contains(StrongDonor)) effects = effects.Select(effect => effect == Halogen ? NoEffect : effect).ToList();

            for (var i = 0; i < 6; i++)
            {
                var hydrogen = GetNeighbors(ring.Atoms[i]).FirstOrDefault(atom => atom.IsNeutralHydrogen());
                if (hydrogen == null) continue;

                var energyChange = 0f;
                for (var distance = 1; distance < 6; distance++)
                {
                    energyChange += effects[(i + distance) % 6][(distance <= 3 ? distance : 6 - distance) - 1];
                }

                yield return new Position(hydrogen, energyChange,
                    new[] { 1, 3, 5 }.Any(distance => effects[(i + distance) % 6] == StrongDonor));
            }
        }

        private float[] GetEffect(Ring ring, Atom ringAtom)
        {
            if (_aromaticRings.Any(other => other != ring && other.Atoms.Contains(ringAtom))) return FusedRing;

            var group = GetNeighbors(ringAtom).First(atom => !ring.Atoms.Contains(atom));
            if (group.FormalCharge > 0) return Acceptor;
            if (group.FormalCharge < 0) return StrongDonor;

            switch (group.GetElement())
            {
                case Element.Oxygen:
                case Element.Nitrogen:
                    if (HasDoubleBondToHeteroAtom(group)) return Acceptor;
                    //Note: next to a C=O the free electrons are shared with it, so there is less for the ring
                    return GetNeighbors(group).Any(atom => atom != ringAtom && HasDoubleBondToHeteroAtom(atom))
                        ? Donor
                        : StrongDonor;
                case Element.Sulfur:
                    return HasDoubleBondToHeteroAtom(group) ? Acceptor : Donor;
                case Element.Fluorine:
                case Element.Chlorine:
                case Element.Bromine:
                case Element.Iodine:
                    return Halogen;
                case Element.Carbon:
                    var halogens = GetNeighbors(group).Count(atom => atom.GetElement() is Element.Fluorine
                        or Element.Chlorine or Element.Bromine or Element.Iodine);
                    return HasDoubleBondToHeteroAtom(group) || halogens >= 3 ? Acceptor : WeakDonor;
                default:
                    return NoEffect;
            }
        }

        private bool HasDoubleBondToHeteroAtom(Atom atom)
        {
            return _formula.GetAtomBonds(atom).Any(bond => bond.GetBondType() != Bond.BondType.Single &&
                                                           bond.GetDestinationAtom().GetElement() != Element.Carbon);
        }

        private IEnumerable<Atom> GetNeighbors(Atom atom)
        {
            return _formula.GetAtomBonds(atom).Select(bond => bond.GetDestinationAtom());
        }
    }
}
