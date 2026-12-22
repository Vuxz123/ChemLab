using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.api.atom;
using com.ethnicthv.chemlab.engine.api.molecule.formula;
using UnityEngine;
using Random = System.Random;

namespace com.ethnicthv.chemlab.client.model.position.topology.rings
{
    /// <summary>
    /// The shape of the rings that share atoms with each other. The first ring faces the camera with its first atom up.
    /// Rings that share a bond are flat regular polygons side by side. When these do not fit, as for bridged rings, the
    /// atoms are pulled to the right distance of each other instead.
    /// </summary>
    public class RingSystemShape
    {
        private const float AllowedStretch = 0.1f;
        private const int Attempts = 12;
        private const int Steps = 400;

        // Seen straight from the front, the atoms at the back would be hidden
        private static readonly Quaternion SolidShapeTurn = Quaternion.Euler(20, 25, 0);

        private readonly List<IReadOnlyList<Atom>> _rings = new();
        private readonly List<(Atom First, Atom Second)> _bonds = new();
        private readonly float _bondLength;
        private Dictionary<Atom, Vector3> _positions = new();

        public IReadOnlyDictionary<Atom, Vector3> Positions => _positions;

        /// <param name="formula"> A formula with rings </param>
        /// <param name="atom"> An atom in one of them </param>
        public RingSystemShape(IFormula formula, Atom atom)
        {
            FindRings(formula, atom);
            _bondLength = _bonds.Average(bond => ElementAtomRadius.GetBondLength(bond.First, bond.Second));

            PlacePolygons();
            if (!AreBondsRight()) PullAtoms();
        }

        private void FindRings(IFormula formula, Atom atom)
        {
            var atoms = new HashSet<Atom> { atom };
            var left = formula.GetRings().Select(ring => ring.Atoms).ToList();
            int next;
            while ((next = left.FindIndex(ring => ring.Any(atoms.Contains))) >= 0)
            {
                _rings.Add(left[next]);
                atoms.UnionWith(left[next]);
                left.RemoveAt(next);
            }

            foreach (var ring in _rings)
            {
                for (var i = 0; i < ring.Count; i++)
                {
                    var (first, second) = (ring[i], ring[(i + 1) % ring.Count]);
                    if (!AreBonded(first, second)) _bonds.Add((first, second));
                }
            }
        }

        private bool AreBonded(Atom first, Atom second)
        {
            return _bonds.Contains((first, second)) || _bonds.Contains((second, first));
        }

        #region Flat rings

        private void PlacePolygons()
        {
            var firstCenter = Vector3.down * GetRadius(_rings[0].Count);
            PlacePolygon(_rings[0], 0, 1, Vector3.zero, firstCenter, Vector3.forward);

            var placed = new List<(IReadOnlyList<Atom> Ring, Vector3 Center, Vector3 Normal)>
            {
                (_rings[0], firstCenter, Vector3.forward)
            };
            var left = _rings.Skip(1).ToList();
            while (left.Count > 0)
            {
                //Note: a shared bond fixes the place of a ring, so these go first
                var ring = left.Find(ring => FindSharedBond(ring) >= 0) ??
                           left.Find(ring => ring.Any(_positions.ContainsKey));
                left.Remove(ring);

                var start = FindSharedBond(ring);
                var sharesBond = start >= 0;
                if (!sharesBond) start = ring.ToList().FindIndex(_positions.ContainsKey);

                var first = ring[start];
                var second = ring[(start + 1) % ring.Count];
                var neighbor = placed.Find(other => other.Ring.Contains(first) &&
                                                    (!sharesBond || other.Ring.Contains(second)));
                //Note: the bond can also be between two rings that are already placed
                if (neighbor.Ring == null) neighbor = placed.Find(other => other.Ring.Contains(first));

                Vector3 center;
                Vector3 normal;
                if (sharesBond)
                {
                    var middle = (_positions[first] + _positions[second]) / 2;
                    normal = neighbor.Normal;
                    center = middle + (middle - neighbor.Center).normalized *
                        (GetRadius(ring.Count) * Mathf.Cos(Mathf.PI / ring.Count));
                }
                else
                {
                    //Note: with one shared atom the rings are crossed
                    var outward = (_positions[first] - neighbor.Center).normalized;
                    normal = Vector3.Cross(outward, neighbor.Normal);
                    center = _positions[first] + outward * GetRadius(ring.Count);
                }

                var direction = 1;
                if (sharesBond)
                {
                    var turned = Turn(_positions[first], center, normal, 360f / ring.Count);
                    var turnedBack = Turn(_positions[first], center, normal, -360f / ring.Count);
                    if (Vector3.Distance(turnedBack, _positions[second]) < Vector3.Distance(turned, _positions[second]))
                        direction = -1;
                }

                PlacePolygon(ring, start, direction, _positions[first], center, normal);
                placed.Add((ring, center, normal));
            }
        }

        private int FindSharedBond(IReadOnlyList<Atom> ring)
        {
            return Enumerable.Range(0, ring.Count).Where(i =>
                    _positions.ContainsKey(ring[i]) && _positions.ContainsKey(ring[(i + 1) % ring.Count]))
                .DefaultIfEmpty(-1).First();
        }

        private void PlacePolygon(IReadOnlyList<Atom> ring, int start, int direction, Vector3 startPosition,
            Vector3 center, Vector3 normal)
        {
            for (var i = 0; i < ring.Count; i++)
            {
                _positions.TryAdd(ring[(start + i) % ring.Count],
                    Turn(startPosition, center, normal, direction * i * 360f / ring.Count));
            }
        }

        private static Vector3 Turn(Vector3 position, Vector3 center, Vector3 normal, float angle)
        {
            return center + Quaternion.AngleAxis(angle, normal) * (position - center);
        }

        private float GetRadius(int size)
        {
            return _bondLength / (2 * Mathf.Sin(Mathf.PI / size));
        }

        private bool AreBondsRight()
        {
            var atoms = _positions.Keys.ToList();
            for (var i = 0; i < atoms.Count; i++)
            {
                for (var j = 0; j < i; j++)
                {
                    var distance = Vector3.Distance(_positions[atoms[i]], _positions[atoms[j]]) / _bondLength;
                    if (distance < 1 - AllowedStretch) return false;
                    if (distance > 1 + AllowedStretch && AreBonded(atoms[i], atoms[j])) return false;
                }
            }

            return true;
        }

        #endregion

        #region Other rings

        /// <summary>
        /// Start from random places and pull the atoms together or apart, then keep the best attempt.
        /// The random numbers are always the same ones, so a molecule always has the same shape.
        /// </summary>
        private void PullAtoms()
        {
            var atoms = _positions.Keys.ToList();
            var pairs = FindDistances(atoms);
            var random = new Random(1);
            var size = _bondLength * Mathf.Pow(atoms.Count, 1f / 3);

            Vector3[] best = null;
            var bestError = float.PositiveInfinity;
            for (var attempt = 0; attempt < Attempts; attempt++)
            {
                var points = atoms.Select(_ => new Vector3((float)random.NextDouble(), (float)random.NextDouble(),
                    (float)random.NextDouble()) * size).ToArray();
                var error = 0f;
                for (var step = 0; step < Steps; step++) error = Pull(points, pairs);

                if (error >= bestError) continue;
                bestError = error;
                best = points;
            }

            var turn = FaceTheCamera(_rings[0].Select(atom => best[atoms.IndexOf(atom)]).ToList());
            var start = best[atoms.IndexOf(_rings[0][0])];
            _positions = atoms.Select((atom, i) => (atom, position: turn * (best[i] - start)))
                .ToDictionary(entry => entry.atom, entry => entry.position);
        }

        /// <summary>
        /// The bonds have a fixed length, and so do the pairs with one atom between them, as the angles of a ring depend
        /// on its size. The other atoms only have to stay apart.
        /// </summary>
        private List<(int, int, float Distance, float Strength, bool IsMinimum)> FindDistances(List<Atom> atoms)
        {
            var pairs = new List<(int, int, float, float, bool)>();
            for (var i = 0; i < atoms.Count; i++)
            {
                for (var j = 0; j < i; j++)
                {
                    var (first, second) = (atoms[i], atoms[j]);
                    if (AreBonded(first, second))
                    {
                        pairs.Add((i, j, _bondLength, 0.5f, false));
                        continue;
                    }

                    var ring = _rings.Where(ring => AreTwoBondsApart(ring, first, second))
                        .OrderBy(ring => ring.Count).FirstOrDefault();
                    if (ring != null)
                        pairs.Add((i, j, _bondLength * Mathf.Min(1.65f, 2 * Mathf.Cos(Mathf.PI / ring.Count)), 0.1f, false));
                    else
                        pairs.Add((i, j, _bondLength * 1.6f, 0.1f, true));
                }
            }

            return pairs;
        }

        private static bool AreTwoBondsApart(IReadOnlyList<Atom> ring, Atom first, Atom second)
        {
            return Enumerable.Range(0, ring.Count).Any(i =>
                (ring[i] == first && ring[(i + 2) % ring.Count] == second) ||
                (ring[i] == second && ring[(i + 2) % ring.Count] == first));
        }

        private static float Pull(Vector3[] points, List<(int, int, float, float, bool)> pairs)
        {
            var error = 0f;
            foreach (var (i, j, distance, strength, isMinimum) in pairs)
            {
                var line = points[j] - points[i];
                var length = line.magnitude;
                if (isMinimum && length >= distance) continue;

                var difference = length - distance;
                error += strength * difference * difference;
                var move = line * (strength * 0.5f * difference / Mathf.Max(length, 0.001f));
                points[i] += move;
                points[j] -= move;
            }

            return error;
        }

        private static Quaternion FaceTheCamera(List<Vector3> ring)
        {
            var center = ring.Aggregate(Vector3.zero, (sum, point) => sum + point) / ring.Count;
            var up = ring[0] - center;
            var normal = Vector3.Cross(up, ring[1] - center);
            return SolidShapeTurn * Quaternion.Inverse(Quaternion.LookRotation(normal, up));
        }

        #endregion
    }
}
