using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.api.element;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.model.crystal
{
    /// <summary>
    /// Where the ions or the atoms of a crystal are. The places are parts of a cell, which is repeated in all directions.
    /// </summary>
    public sealed class CrystalLattice
    {
        private static readonly Vector3[] Corners = { new(0, 0, 0) };
        private static readonly Vector3[] Center = { new(0.5f, 0.5f, 0.5f) };
        private static readonly Vector3[] Edges = { new(0.5f, 0, 0), new(0, 0.5f, 0), new(0, 0, 0.5f) };

        private static readonly Vector3[] CornersAndFaces =
            { new(0, 0, 0), new(0.5f, 0.5f, 0), new(0.5f, 0, 0.5f), new(0, 0.5f, 0.5f) };

        private static readonly Vector3[] EdgesAndCenter = Edges.Concat(Center).ToArray();

        // The middles of the 8 small cubes of a cell, and every second one of them
        private static readonly Vector3[] Eighths = (from x in new[] { 0.25f, 0.75f }
            from y in new[] { 0.25f, 0.75f }
            from z in new[] { 0.25f, 0.75f }
            select new Vector3(x, y, z)).ToArray();

        private static readonly Vector3[] HalfOfEighths =
            { new(0.25f, 0.25f, 0.25f), new(0.75f, 0.75f, 0.25f), new(0.75f, 0.25f, 0.75f), new(0.25f, 0.75f, 0.75f) };

        private static readonly CrystalLattice SodiumChloride = new(CornersAndFaces, EdgesAndCenter);
        private static readonly CrystalLattice CesiumChloride = new(Center, Corners);
        private static readonly CrystalLattice ZincSulfide = new(HalfOfEighths, CornersAndFaces);
        private static readonly CrystalLattice CalciumFluoride = new(CornersAndFaces, Eighths);
        private static readonly CrystalLattice SodiumOxide = new(Eighths, CornersAndFaces);
        private static readonly CrystalLattice AluminumFluoride = new(Corners, Edges);
        private static readonly CrystalLattice SodiumNitride = new(Edges, Corners);

        private static readonly CrystalLattice FaceCentered = new(CornersAndFaces);
        private static readonly CrystalLattice BodyCentered = new(Corners.Concat(Center).ToArray());

        private static readonly Vector3[] Hexagon = Enumerable.Range(0, 6)
            .Select(i => Quaternion.Euler(0, 60 * i, 0) * Vector3.right).Append(Vector3.zero).ToArray();

        // Two layers of hexagons with a triangle between them, over the gaps of the lower one
        private static readonly Vector3[] HexagonalPrism = Hexagon
            .Concat(Hexagon.Select(place => place + 1.6330f * Vector3.up))
            .Concat(Enumerable.Range(0, 3)
                .Select(i => Quaternion.Euler(0, 30 + 120 * i, 0) * new Vector3(0.5774f, 0.8165f, 0))).ToArray();

        private static readonly HashSet<Element> BodyCenteredMetals = new()
        {
            Element.Lithium, Element.Sodium, Element.Potassium, Element.Rubidium, Element.Cesium, Element.Barium,
            Element.Radium, Element.Vanadium, Element.Chromium, Element.Manganese, Element.Iron, Element.Niobium,
            Element.Molybdenum, Element.Tantalum, Element.Tungsten, Element.Europium
        };

        private static readonly HashSet<Element> HexagonalMetals = new()
        {
            Element.Beryllium, Element.Magnesium, Element.Scandium, Element.Titanium, Element.Cobalt, Element.Zinc,
            Element.Yttrium, Element.Zirconium, Element.Technetium, Element.Ruthenium, Element.Cadmium,
            Element.Lanthanum, Element.Praseodymium, Element.Neodymium, Element.Promethium, Element.Samarium,
            Element.Gadolinium, Element.Terbium, Element.Dysprosium, Element.Holmium, Element.Erbium, Element.Thulium,
            Element.Lutetium, Element.Hafnium, Element.Rhenium, Element.Osmium, Element.Thallium
        };

        private readonly Vector3[][] _places;

        private CrystalLattice(params Vector3[][] places)
        {
            _places = places;
        }

        public static IEnumerable<Vector3> GetMetalPlaces(Element metal)
        {
            if (HexagonalMetals.Contains(metal)) return HexagonalPrism;
            return (BodyCenteredMetals.Contains(metal) ? BodyCentered : FaceCentered).GetPlaces(true)
                .Select(place => place.Position);
        }

        /// <summary>
        /// The usual lattice of salts with these counts. The real one of large ions is often less regular.
        /// </summary>
        /// <param name="positive"> The element of the positive ion, null if it has several atoms </param>
        /// <param name="positiveCount"> How many there are for some negative ions </param>
        /// <param name="negative"> The element of the negative ion, null if it has several atoms </param>
        /// <param name="negativeCount"> How many there are for the positive ions </param>
        /// <returns> null if there is no simple lattice </returns>
        public static CrystalLattice FindForSalt(Element? positive, int positiveCount, Element? negative,
            int negativeCount)
        {
            return (positiveCount, negativeCount) switch
            {
                (1, 1) when positive is Element.Cesium && negative is Element.Chlorine or Element.Bromine or Element.Iodine
                    => CesiumChloride,
                (1, 1) when positive is Element.Zinc or Element.Cadmium or Element.Mercury && negative is Element.Sulfur
                    => ZincSulfide,
                (1, 1) => SodiumChloride,
                (1, 2) => CalciumFluoride,
                (2, 1) => SodiumOxide,
                (1, 3) => AluminumFluoride,
                (3, 1) => SodiumNitride,
                _ => null
            };
        }

        /// <summary>
        /// The places in one cell.
        /// </summary>
        /// <param name="hasAllSides"> Also have the places on the last sides, which belong to the next cells </param>
        /// <returns> The place and which of the ions is there </returns>
        public List<(int Ion, Vector3 Position)> GetPlaces(bool hasAllSides)
        {
            var places = new List<(int, Vector3)>();
            for (var ion = 0; ion < _places.Length; ion++)
            {
                foreach (var place in _places[ion])
                {
                    for (var x = place.x; IsInside(x); x++)
                    for (var y = place.y; IsInside(y); y++)
                    for (var z = place.z; IsInside(z); z++)
                    {
                        places.Add((ion, new Vector3(x, y, z)));
                    }
                }
            }

            return places;

            bool IsInside(float value) => hasAllSides ? value <= 1 : value < 1;
        }
    }
}
