using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.client.model.position.topology;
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

        private readonly DefaultLinear _linear = new();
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
            foreach (var angle in Twists)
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

        private Vector3 GetOffset(Atom atom, GenericAtomModel previous)
        {
            var parentAtom = previous.ParentAtom?.GetAtom();
            var inDirection = previous.ParentAtom == null
                ? Vector3.right
                : (previous.Position - previous.ParentAtom.Position).normalized;

            var neighbors = _formula.GetAtomBonds(previous.GetAtom()).Select(bond => bond.GetDestinationAtom()).ToList();
            var direction = GetDirection(inDirection, neighbors.Count,
                FreeElectronPairs.Count(_formula, previous.GetAtom()), GetBranchIndex(atom, parentAtom, neighbors));
            return direction * ElementAtomRadius.GetBondLength(previous.GetAtom(), atom);
        }

        private Vector3 GetDirection(Vector3 inDirection, int neighborCount, int freePairs, int branchIndex)
        {
            //Note: two bonds always fit in a plane, so these molecules stay as flat as possible
            if (neighborCount == 2 && freePairs > 0)
                return _linear.GetBentPosition(inDirection, freePairs == 1 ? 120f : 104.5f, branchIndex);

            //Note: a free pair takes the place of a branch
            var placeCount = neighborCount == 3 ? Mathf.Min(4, neighborCount + freePairs) : neighborCount;
            return _linear.GetNextPriorityPosition(inDirection, placeCount, branchIndex);
        }

        /// <summary>
        /// The index 0 points back to the parent, so the parent always takes it.
        /// </summary>
        private static int GetBranchIndex(Atom atom, Atom parentAtom, List<Atom> neighbors)
        {
            var index = parentAtom == null ? 0 : 1;
            foreach (var neighbor in neighbors)
            {
                if (neighbor == atom) return index;
                if (neighbor != parentAtom) index++;
            }

            throw new System.Exception("Branch index not found");
        }
    }
}
