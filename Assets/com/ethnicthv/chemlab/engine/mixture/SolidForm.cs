using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.molecule;

namespace com.ethnicthv.chemlab.engine.mixture
{
    /// <summary>
    /// The shape of the pieces of a solid. Only the surface reacts, so a thin foil is gone much sooner than a granule.
    /// </summary>
    public sealed class SolidForm
    {
        /// <summary> Fine grains, 0.1 mm </summary>
        public static readonly SolidForm Powder = new("Powder", 0.01, 3);

        /// <summary> As the aluminum foil of a kitchen, 0.02 mm </summary>
        public static readonly SolidForm Foil = new("Foil", 0.002, 1);

        /// <summary> As the ribbon of magnesium, 0.2 mm </summary>
        public static readonly SolidForm Ribbon = new("Ribbon", 0.02, 1);

        /// <summary> 0.5 mm </summary>
        public static readonly SolidForm Wire = new("Wire", 0.05, 2);

        /// <summary> 0.5 mm </summary>
        public static readonly SolidForm Sheet = new("Sheet", 0.05, 1);

        /// <summary> 2 mm </summary>
        public static readonly SolidForm Granules = new("Granules", 0.2, 3);

        /// <summary> What a reaction makes, about a thousandth of a millimeter </summary>
        internal static readonly SolidForm Precipitate = new("Precipitate", 0.0001, 3);

        public static readonly IReadOnlyList<SolidForm> All = new[] { Powder, Foil, Ribbon, Wire, Sheet, Granules };

        private const double CubicCentimetersPerLiter = 1000;

        public readonly string Name;

        /// <summary> The thickness of a piece, in cm </summary>
        public readonly double Size;

        /// <summary> From how many sides it gets smaller: 1 for something flat, 2 for a wire and 3 for a grain </summary>
        public readonly int Dimensions;

        private SolidForm(string name, double size, int dimensions)
        {
            Name = name;
            Size = size;
            Dimensions = dimensions;
        }

        /// <summary> The forms that a solid can have. Only metals can be rolled or drawn </summary>
        public static IEnumerable<SolidForm> FindFor(Molecule solid)
        {
            return All.Where(form => solid.IsMetal || form.Dimensions == 3);
        }

        /// <returns> In cm² for a mole of whole pieces </returns>
        public double GetSurface(Molecule solid)
        {
            return 2 * Dimensions / Size * GetMolarVolume(solid);
        }

        /// <returns> In cm³ </returns>
        internal static double GetMolarVolume(Molecule solid)
        {
            return CubicCentimetersPerLiter / solid.GetPureConcentration();
        }
    }
}
