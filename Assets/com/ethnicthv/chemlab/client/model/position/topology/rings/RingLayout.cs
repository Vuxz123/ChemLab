using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.api.atom;
using com.ethnicthv.chemlab.engine.api.molecule.formula;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.model.position.topology.rings
{
    /// <summary>
    /// Places the rings of a molecule, each group of rings with the atoms around it at once.
    /// </summary>
    public class RingLayout
    {
        // Atoms closer than this look like they are bonded
        private const float ClearDistance = 1.5f;

        private static readonly float[] Twists = { 0, 30, -30, 60, -60, 90 };

        private readonly IFormula _formula;
        private readonly HashSet<Atom> _ringAtoms;
        private readonly HashSet<Atom> _placedRingAtoms = new();
        private readonly Dictionary<Atom, Vector3> _positions = new();

        public RingLayout(IFormula formula)
        {
            _formula = formula;
            _ringAtoms = new HashSet<Atom>(formula.GetRings().SelectMany(ring => ring.Atoms));
        }

        /// <summary>
        /// The position of an atom in a ring or next to one, if the ring is placed.
        /// </summary>
        public bool TryGetPosition(Atom atom, out Vector3 position)
        {
            return _positions.TryGetValue(atom, out position);
        }

        public bool NeedsPlace(Atom atom)
        {
            return _ringAtoms.Contains(atom) && !_placedRingAtoms.Contains(atom);
        }

        /// <param name="atom"> The atom of the rings that is reached first </param>
        /// <param name="position"> The position of this atom </param>
        /// <param name="parent"> The atom it is reached from, null for the first atom of the molecule </param>
        /// <param name="others"> The atoms that are already placed </param>
        public void Place(Atom atom, Vector3 position, GenericAtomModel parent, IEnumerable<GenericAtomModel> others)
        {
            var shape = new RingSystemShape(_formula, atom).Positions;
            _placedRingAtoms.UnionWith(shape.Keys);

            var group = new Dictionary<Atom, Vector3>(shape);
            foreach (var ringAtom in shape.Keys)
            {
                var neighbors = _formula.GetAtomBonds(ringAtom).Select(bond => bond.GetDestinationAtom()).ToList();
                var branches = neighbors.Where(neighbor => !shape.ContainsKey(neighbor)).ToList();
                var directions = GetBranchDirections(shape[ringAtom],
                    neighbors.Where(shape.ContainsKey).Select(neighbor => shape[neighbor]).ToList(), branches.Count);
                for (var i = 0; i < branches.Count; i++)
                {
                    group[branches[i]] = shape[ringAtom] +
                                         directions[i] * ElementAtomRadius.GetBondLength(ringAtom, branches[i]);
                }
            }

            var turn = Quaternion.identity;
            if (parent != null)
            {
                turn = FindTurn(group, atom, position, parent, others.Where(other => other != parent)
                    .Select(other => other.Position)
                    .Concat(_positions.Where(entry => entry.Key != atom && entry.Key != parent.GetAtom())
                        .Select(entry => entry.Value)).ToList());
                group.Remove(parent.GetAtom());
            }

            var start = group[atom];
            foreach (var (placedAtom, place) in group) _positions[placedAtom] = position + turn * (place - start);
        }

        /// <summary>
        /// Turn the group so that its bond to the parent is in the right place, then around this bond until it is clear.
        /// </summary>
        private static Quaternion FindTurn(Dictionary<Atom, Vector3> group, Atom atom, Vector3 position,
            GenericAtomModel parent, List<Vector3> others)
        {
            var toParent = (parent.Position - position).normalized;
            var turn = LookAlong(toParent) * Quaternion.Inverse(LookAlong(group[parent.GetAtom()] - group[atom]));
            var offsets = group.Where(entry => entry.Key != atom && entry.Key != parent.GetAtom())
                .Select(entry => entry.Value - group[atom]).ToList();

            var best = turn;
            var bestDistance = -1f;
            foreach (var twist in Twists)
            {
                var twisted = Quaternion.AngleAxis(twist, toParent) * turn;
                var distance = offsets.Select(offset => position + twisted * offset)
                    .SelectMany(_ => others, Vector3.Distance).DefaultIfEmpty(float.PositiveInfinity).Min();
                if (distance <= bestDistance) continue;

                best = twisted;
                bestDistance = distance;
                if (distance >= ClearDistance) break;
            }

            return best;
        }

        /// <summary>
        /// A rotation with its up side along the direction, which keeps the front facing the camera as much as it can.
        /// </summary>
        private static Quaternion LookAlong(Vector3 direction)
        {
            var front = Vector3.ProjectOnPlane(Vector3.forward, direction);
            if (front.sqrMagnitude < 0.01f) front = Vector3.ProjectOnPlane(Vector3.up, direction);
            return Quaternion.LookRotation(front, direction);
        }

        /// <summary>
        /// Away from the neighbors in the rings. Several branches are spread over both sides of the ring.
        /// </summary>
        private static List<Vector3> GetBranchDirections(Vector3 position, List<Vector3> ringNeighbors, int count)
        {
            var toNeighbors = ringNeighbors.Select(neighbor => (neighbor - position).normalized).ToList();
            var normal = Vector3.Cross(toNeighbors[0], toNeighbors[1]).normalized;
            if (normal.z < 0) normal = -normal;

            var outward = -toNeighbors.Aggregate(Vector3.zero, (sum, direction) => sum + direction);
            //Note: between flat rings there is only room in front and behind
            outward = outward.magnitude < 0.3f ? normal : outward.normalized;
            var side = Vector3.ProjectOnPlane(normal, outward);
            if (side.sqrMagnitude < 0.01f) side = toNeighbors[0];

            var axis = Vector3.Cross(outward, side).normalized;
            var angle = count < 3 ? 90f : 180f / count;
            return Enumerable.Range(0, count)
                .Select(i => Quaternion.AngleAxis(((count - 1) / 2f - i) * angle, axis) * outward).ToList();
        }
    }
}
