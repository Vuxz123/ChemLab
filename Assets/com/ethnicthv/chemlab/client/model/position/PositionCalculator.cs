using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.client.model.position.topology;
using com.ethnicthv.chemlab.engine.api;
using com.ethnicthv.chemlab.engine.api.atom;
using com.ethnicthv.chemlab.engine.api.molecule.formula;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.model.position
{
    /// <summary>
    /// Places the atoms of the chains of one molecule, each one from the atom before it.
    /// </summary>
    public class PositionCalculator
    {
        // Atoms closer than this overlap
        private const float ClearDistance = 1.2f;

        private static readonly float[] Twists = { 0, 180, 60, -60, 120, -120, 90, -90 };

        private readonly IFormula _formula;
        private readonly Dictionary<Atom, Quaternion> _twists = new();

        public PositionCalculator(IFormula formula)
        {
            _formula = formula;
        }

        /// <param name="atom"> The atom to place </param>
        /// <param name="previous"> The atom it is reached from </param>
        /// <param name="placed"> The positions of all the atoms that already have one </param>
        public Vector3 GetPosition(Atom atom, GenericAtomModel previous, IReadOnlyDictionary<Atom, Vector3> placed)
        {
            var previousAtom = previous.GetAtom();
            if (!_twists.TryGetValue(previousAtom, out var twist))
            {
                twist = FindTwist(previous, placed);
                _twists.Add(previousAtom, twist);
            }

            return previous.Position + twist * GetOffset(atom, previous);
        }

        /// <summary>
        /// Turn all the atoms after this one around its bond to the parent, if they would overlap with others.
        /// </summary>
        private Quaternion FindTwist(GenericAtomModel previous, IReadOnlyDictionary<Atom, Vector3> placed)
        {
            if (previous.ParentAtom == null) return Quaternion.identity;

            var parentAtom = previous.ParentAtom.GetAtom();
            var axis = previous.Position - previous.ParentAtom.Position;
            var offsets = _formula.GetAtomBonds(previous.GetAtom()).Select(bond => bond.GetDestinationAtom())
                .Where(atom => atom != parentAtom).Select(atom => GetOffset(atom, previous)).ToList();
            var others = placed.Where(entry => entry.Key != previous.GetAtom() && entry.Key != parentAtom)
                .Select(entry => entry.Value).ToList();

            var best = Quaternion.identity;
            var bestDistance = -1f;
            foreach (var angle in FindDoubleBondTwists(previous, placed, axis) ?? Twists)
            {
                var twist = Quaternion.AngleAxis(angle, axis);
                var distance = offsets.Select(offset => previous.Position + twist * offset)
                    .SelectMany(_ => others, Vector3.Distance).DefaultIfEmpty(float.PositiveInfinity).Min();
                if (distance <= bestDistance) continue;

                best = twist;
                bestDistance = distance;
                if (distance >= ClearDistance) break;
            }

            return best;
        }

        /// <summary>
        /// Around a double bond, everything is in one plane. When its sides are known, there is only one way to turn it.
        /// </summary>
        /// <returns> null if it can turn </returns>
        private float[] FindDoubleBondTwists(GenericAtomModel previous, IReadOnlyDictionary<Atom, Vector3> placed,
            Vector3 axis)
        {
            var (first, second) = (previous.ParentAtom.GetAtom(), previous.GetAtom());
            var bonds = _formula.GetAtomBonds(second);
            if (bonds.First(bond => bond.GetDestinationAtom() == first).GetBondType() != Bond.BondType.Double ||
                bonds.Count > 3 || _formula.GetAtomBonds(first).Count > 3) return null;

            var sides = _formula.FindSides(first, second);
            var firstEnd = sides?.FirstEnd ?? FindEnd(first, second);
            var secondEnd = sides?.SecondEnd ?? FindEnd(second, first);
            if (firstEnd == null || secondEnd == null || !placed.TryGetValue(firstEnd, out var firstPosition)) return null;

            var firstSide = Vector3.ProjectOnPlane(firstPosition - previous.ParentAtom.Position, axis);
            var secondSide = Vector3.ProjectOnPlane(GetOffset(secondEnd, previous), axis);
            //Note: with only two bonds in a line, there is no side
            if (firstSide.sqrMagnitude < 0.01f || secondSide.sqrMagnitude < 0.01f) return null;

            var toSameSide = Vector3.SignedAngle(secondSide, firstSide, axis);
            if (sides.HasValue) return new[] { sides.Value.IsSameSide ? toSameSide : toSameSide + 180 };
            return Mathf.Abs(toSameSide) < 90
                ? new[] { toSameSide, toSameSide + 180 }
                : new[] { toSameSide + 180, toSameSide };
        }

        private Atom FindEnd(Atom atom, Atom other)
        {
            return _formula.GetAtomBonds(atom).Select(bond => bond.GetDestinationAtom()).FirstOrDefault(end => end != other);
        }

        private Vector3 GetOffset(Atom atom, GenericAtomModel previous)
        {
            var parentAtom = previous.ParentAtom?.GetAtom();
            var inDirection = previous.ParentAtom == null
                ? Vector3.right
                : (previous.Position - previous.ParentAtom.Position).normalized;

            var direction = new AtomShape(_formula, previous.GetAtom()).GetDirection(inDirection, parentAtom, atom);
            return direction * ElementAtomRadius.GetBondLength(previous.GetAtom(), atom);
        }
    }
}
