using System.Linq;
using com.ethnicthv.chemlab.engine.api.atom;
using com.ethnicthv.chemlab.engine.api.molecule.formula;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.model.position.topology.rings
{
    /// <summary>
    /// A flat regular ring facing the camera, with its branches pointing away from the center.
    /// </summary>
    public static class RingTopology
    {
        /// <param name="formula"> A formula with a ring </param>
        /// <param name="ringAtom"> The atom to start from, in the ring </param>
        /// <param name="neighbor"> The next atom of the ring, or the first one of a branch </param>
        public static Vector3 GetDirection(IFormula formula, Atom ringAtom, Atom neighbor)
        {
            //TODO: rings that share atoms are still placed one by one, without turning the second one to fit
            var rings = formula.GetRings().Where(ring => ring.Atoms.Contains(ringAtom)).ToList();
            var ringAtoms = (rings.Find(ring => ring.Atoms.Contains(neighbor)) ?? rings[0]).Atoms.ToList();
            var outward = GetCorner(ringAtoms.IndexOf(ringAtom), ringAtoms.Count);

            var neighborIndex = ringAtoms.IndexOf(neighbor);
            if (neighborIndex >= 0) return (GetCorner(neighborIndex, ringAtoms.Count) - outward).normalized;

            var branches = formula.GetAtomBonds(ringAtom).Select(bond => bond.GetDestinationAtom())
                .Where(atom => !ringAtoms.Contains(atom)).ToList();
            if (branches.Count == 1) return outward;

            //Note: two branches, one on each side of the ring
            return (outward + (branches.IndexOf(neighbor) == 0 ? Vector3.forward : Vector3.back)).normalized;
        }

        private static Vector3 GetCorner(int index, int size)
        {
            return Quaternion.AngleAxis(360f / size * index, Vector3.forward) * Vector3.up;
        }
    }
}
