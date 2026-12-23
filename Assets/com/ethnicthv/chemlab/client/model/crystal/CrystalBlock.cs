using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.api;
using com.ethnicthv.chemlab.engine.api.atom;
using com.ethnicthv.chemlab.engine.api.element;
using com.ethnicthv.chemlab.engine.api.molecule.formula;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.model.crystal
{
    /// <summary>
    /// A small block of a salt or a metal, as they have no molecules.
    /// </summary>
    public static class CrystalBlock
    {
        private const int MaxAtoms = 60;
        private const int MaxUnits = 8;

        // The space between the surfaces of two atoms
        private const float SaltGap = 1;

        // Atoms of a metal touch, but all have the same color, so they could not be told apart
        private const float MetalGap = 2;

        // Turned to see more than the front layer
        private static readonly Quaternion Rotation = Quaternion.Euler(-19, 27, 0);

        private readonly struct Ion
        {
            public readonly List<GenericAtomModel> Atoms;
            public readonly Vector3 Center;
            public readonly float Radius;
            public readonly float Charge;
            public readonly int Count;

            public Ion(List<GenericAtomModel> atoms, int count)
            {
                Atoms = atoms;
                Count = count;
                Charge = atoms.Sum(atom => atom.GetAtom().FormalCharge);
                var center = atoms.Aggregate(Vector3.zero, (sum, atom) => sum + atom.Position) / atoms.Count;
                Center = center;
                Radius = atoms.Max(atom => Vector3.Distance(atom.Position, center) + atom.Radius);
            }

            public Element? GetElement()
            {
                return Atoms.Count == 1 ? Atoms[0].GetAtom().GetElement() : null;
            }
        }

        public static bool IsFor(IFormula formula)
        {
            return formula.GetParts().Count > 1 || IsMetal(formula.GetAtoms());
        }

        private static bool IsMetal(IReadOnlyList<Atom> atoms)
        {
            return atoms.Count == 1 && atoms[0].FormalCharge == 0 && atoms[0].GetElement() != Element.Mercury &&
                   atoms[0].GetProperty().Group == ElementGroup.Metals;
        }

        /// <param name="parts"> The atoms of each part of the formula, placed as if there were no other parts </param>
        /// <param name="center"> The middle of the block </param>
        /// <returns> Copies of the parts, the one at the upper right first, where a charge has the most space </returns>
        public static List<List<GenericAtomModel>> Create(IEnumerable<List<GenericAtomModel>> parts, Vector3 center)
        {
            var ions = parts.GroupBy(GetKind).Select(same => new Ion(same.First(), same.Count()))
                .OrderByDescending(ion => ion.Charge).ToList();
            var isMetal = ions.Count == 1;
            var places = FindPlaces(ions);
            var scale = FindScale(places, ions, isMetal ? MetalGap : SaltGap);

            var middle = (places.Aggregate(places[0].Position, (low, place) => Vector3.Min(low, place.Position)) +
                          places.Aggregate(places[0].Position, (high, place) => Vector3.Max(high, place.Position))) / 2;
            var copies = places.Select(place => (place.Ion, Position: Rotation * (place.Position - middle) * scale))
                .OrderByDescending(place => place.Position.x + place.Position.y)
                .Select(place => Copy(ions[place.Ion], place.Position)).ToList();

            //Note: turned, the block has no longer the same middle
            var atoms = copies.SelectMany(copy => copy).ToList();
            var lowest = atoms.Aggregate(atoms[0].Position, (low, atom) => Vector3.Min(low, atom.Position));
            var highest = atoms.Aggregate(atoms[0].Position, (high, atom) => Vector3.Max(high, atom.Position));
            foreach (var atom in atoms) atom.Position += center - (lowest + highest) / 2;
            return copies;
        }

        private static string GetKind(List<GenericAtomModel> atoms)
        {
            return string.Join(",", atoms.Select(atom => atom.GetAtom()).GroupBy(atom => atom.GetElement())
                       .OrderBy(same => same.Key).Select(same => same.Key + " " + same.Count())) + " " +
                   atoms.Sum(atom => atom.GetAtom().FormalCharge);
        }

        private static List<GenericAtomModel> Copy(Ion ion, Vector3 position)
        {
            return ion.Atoms.Select(atom => new GenericAtomModel(atom.GetAtom())
            {
                Position = position + Rotation * (atom.Position - ion.Center)
            }).ToList();
        }

        private static List<(int Ion, Vector3 Position)> FindPlaces(List<Ion> ions)
        {
            if (ions.Count == 1 && ions[0].Charge == 0 && ions[0].GetElement() is { } metal)
                return CrystalLattice.GetMetalPlaces(metal).Select(place => (0, place)).ToList();

            var lattice = ions.Count == 2 && ions[0].Charge > 0 && ions[1].Charge < 0
                ? CrystalLattice.FindForSalt(ions[0].GetElement(), ions[0].Count, ions[1].GetElement(), ions[1].Count)
                : null;
            if (lattice == null) return FillGrid(ions);

            foreach (var hasAllSides in new[] { true, false })
            {
                var places = lattice.GetPlaces(hasAllSides);
                if (places.Sum(place => ions[place.Ion].Atoms.Count) <= MaxAtoms) return places;
            }

            return FillGrid(ions);
        }

        /// <summary>
        /// For salts without a simple lattice: whole units in a grid, with opposite charges next to each other.
        /// </summary>
        private static List<(int, Vector3)> FillGrid(List<Ion> ions)
        {
            var units = Mathf.Clamp(MaxAtoms / ions.Sum(ion => ion.Count * ion.Atoms.Count), 1, MaxUnits);
            var left = ions.Select(ion => ion.Count * units).ToArray();
            var total = left.Sum();
            var side = Mathf.CeilToInt(Mathf.Pow(total, 1 / 3f) - 0.001f);

            var places = new List<(int Ion, Vector3 Position)>();
            for (var i = 0; i < total; i++)
            {
                var position = new Vector3(i % side, i / side % side, i / (side * side));
                var near = places.Where(place => Vector3.Distance(place.Position, position) < 1.1f)
                    .Sum(place => ions[place.Ion].Charge);
                //Note: of equally good ones, the one with the most left, so that none is only at the end
                var best = Enumerable.Range(0, ions.Count).Where(ion => left[ion] > 0)
                    .OrderBy(ion => ions[ion].Charge * near).ThenByDescending(ion => left[ion]).First();
                left[best]--;
                places.Add((best, position));
            }

            return places;
        }

        /// <summary>
        /// The size of a cell that leaves enough space between all the parts.
        /// </summary>
        private static float FindScale(List<(int Ion, Vector3 Position)> places, List<Ion> ions, float gap)
        {
            var scale = 0f;
            for (var i = 0; i < places.Count; i++)
            {
                for (var j = 0; j < i; j++)
                {
                    var space = ions[places[i].Ion].Radius + ions[places[j].Ion].Radius + gap;
                    scale = Mathf.Max(scale, space / Vector3.Distance(places[i].Position, places[j].Position));
                }
            }

            return scale;
        }
    }
}
