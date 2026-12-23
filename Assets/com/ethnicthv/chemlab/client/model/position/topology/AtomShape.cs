using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.api;
using com.ethnicthv.chemlab.engine.api.atom;
using com.ethnicthv.chemlab.engine.api.element;
using com.ethnicthv.chemlab.engine.api.molecule.formula;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.model.position.topology
{
    /// <summary>
    /// The directions of the bonds of one atom. The bonds and the free electron pairs around it stay as far from each
    /// other as they can. In metals only the bonds count, and some of them prefer a square.
    /// </summary>
    public class AtomShape
    {
        private const float BentByOnePair = 120f;
        private const float BentByOneElectron = 134f;
        private const float BentByTwoPairs = 104.5f;

        // The free electron pairs take the last places, except with 7 places where they are above and below
        private static readonly Vector3[] Tetrahedron =
        {
            new Vector3(1, 1, 1).normalized, new Vector3(-1, 1, -1).normalized,
            new Vector3(-1, -1, 1).normalized, new Vector3(1, -1, -1).normalized
        };

        private static readonly Vector3[] TrigonalBipyramid =
        {
            Vector3.up, Vector3.down, OnCircle(0), OnCircle(120), OnCircle(240)
        };

        private static readonly Vector3[] Octahedron =
        {
            Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back
        };

        private static readonly Vector3[] PentagonalBipyramid =
        {
            OnCircle(0), OnCircle(72), OnCircle(144), OnCircle(216), OnCircle(288), Vector3.up, Vector3.down
        };

        private readonly IFormula _formula;
        private readonly Atom _atom;
        private readonly IReadOnlyList<Bond> _bonds;

        public AtomShape(IFormula formula, Atom atom)
        {
            _formula = formula;
            _atom = atom;
            _bonds = formula.GetAtomBonds(atom);
        }

        /// <param name="inDirection"> The direction from the parent to this atom </param>
        /// <param name="parent"> The atom this one is reached from, null for the first atom </param>
        /// <param name="neighbor"> The atom to find the direction of </param>
        public Vector3 GetDirection(Vector3 inDirection, Atom parent, Atom neighbor)
        {
            var freePairs = IsMetal(_atom) ? 0 : FreeElectronPairs.Count(_formula, _atom);
            var places = IsSquarePlanar() ? Octahedron.Length : CountPlaces(_bonds.Count, freePairs);
            if (places > 4) return GetSortedDirection(GetPlaces(places), inDirection, parent, neighbor);

            var index = GetIndex(parent, neighbor);
            switch (_bonds.Count)
            {
                case 1:
                    return inDirection;
                //Note: two bonds always fit in a plane, so these molecules stay as flat as possible
                case 2:
                    var angle = freePairs switch { 0 => _atom.HasSingleElectron ? BentByOneElectron : 180f, 1 => BentByOnePair, _ => BentByTwoPairs };
                    return GetFlatDirection(inDirection, angle, index);
                case 3 when places == 3:
                    return GetFlatDirection(inDirection, 120f, index);
                default:
                    return Quaternion.FromToRotation(-Tetrahedron[0], inDirection) * Tetrahedron[index];
            }
        }

        private static int CountPlaces(int bonds, int freePairs)
        {
            //Note: with more bonds than this, the free pair stays near the nucleus of the large atom
            return bonds == 6 || bonds > 7 ? bonds : Mathf.Min(7, bonds + freePairs);
        }

        private static Vector3[] GetPlaces(int count)
        {
            return count switch
            {
                5 => TrigonalBipyramid,
                6 => Octahedron,
                7 => PentagonalBipyramid,
                _ => SpreadOverSphere(count)
            };
        }

        /// <summary>
        /// The places are not equal here: double bonds and less electronegative atoms take the ones with more room.
        /// </summary>
        private Vector3 GetSortedDirection(Vector3[] places, Vector3 inDirection, Atom parent, Atom neighbor)
        {
            var sorted = _bonds.OrderBy(bond => bond.GetBondType())
                .ThenByDescending(bond => bond.GetDestinationAtom().GetProperty().Electronegativity)
                .Select(bond => bond.GetDestinationAtom()).ToList();
            var back = places[parent == null ? 0 : sorted.IndexOf(parent)];
            return Quaternion.FromToRotation(back, -inDirection) * places[sorted.IndexOf(neighbor)];
        }

        /// <summary>
        /// The index 0 points back to the parent, so the parent always takes it.
        /// </summary>
        private int GetIndex(Atom parent, Atom neighbor)
        {
            if (neighbor == parent) return 0;
            var others = _bonds.Select(bond => bond.GetDestinationAtom()).Where(atom => atom != parent).ToList();
            return others.IndexOf(neighbor) + (parent == null ? 0 : 1);
        }

        private static Vector3 GetFlatDirection(Vector3 inDirection, float angle, int index)
        {
            var axis = Vector3.Cross(Vector3.up, inDirection);
            if (axis == Vector3.zero) axis = Vector3.Cross(Vector3.right, inDirection);
            return Quaternion.AngleAxis(180f + angle * index, axis) * inDirection;
        }

        private static Vector3 OnCircle(float angle)
        {
            return Quaternion.AngleAxis(angle, Vector3.up) * Vector3.right;
        }

        private static Vector3[] SpreadOverSphere(int count)
        {
            const float goldenAngle = 137.508f;
            return Enumerable.Range(0, count).Select(i =>
            {
                var height = 1f - (2f * i + 1f) / count;
                return OnCircle(goldenAngle * i) * Mathf.Sqrt(1f - height * height) + Vector3.up * height;
            }).ToArray();
        }

        private static bool IsMetal(Atom atom)
        {
            return atom.GetProperty().Group == ElementGroup.Metals && !FreeElectronPairs.IsInMainGroup(atom.GetElement());
        }

        /// <summary>
        /// With 8 outer d electrons, four bonds lie in a plane: always for the heavy metals like platinum, only with
        /// ligands bonded by a carbon for nickel. Copper(II) does it too, except with the large halides.
        /// </summary>
        private bool IsSquarePlanar()
        {
            if (_bonds.Count != 4) return false;

            var element = _atom.GetElement();
            var ligands = _bonds.Select(bond => bond.GetDestinationAtom().GetElement()).ToList();
            return CountOuterDElectrons() switch
            {
                8 => element > Element.Zinc || ligands.All(ligand => ligand == Element.Carbon),
                9 => !ligands.Any(ligand => ligand is Element.Chlorine or Element.Bromine or Element.Iodine),
                _ => false
            };
        }

        /// <returns> -1 if the atom is not a transition metal </returns>
        private int CountOuterDElectrons()
        {
            var number = (int)_atom.GetElement();
            var group = number switch
            {
                >= (int)Element.Scandium and <= (int)Element.Zinc => number - 18,
                >= (int)Element.Yttrium and <= (int)Element.Cadmium => number - 36,
                >= (int)Element.Hafnium and <= (int)Element.Mercury => number - 68,
                _ => -1
            };
            if (group < 0) return -1;

            //Note: the electrons of a bond belong to the ligand
            var oxidationState = _atom.FormalCharge + _bonds.Sum(FreeElectronPairs.GetOrder);
            return group - Mathf.RoundToInt(oxidationState);
        }
    }
}
