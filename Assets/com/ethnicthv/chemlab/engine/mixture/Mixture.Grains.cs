using System;
using System.Collections.Generic;
using com.ethnicthv.chemlab.engine.molecule;

namespace com.ethnicthv.chemlab.engine.mixture
{
    // How large the pieces of the solids are, as only their surface reacts
    public partial class Mixture
    {
        // In cm. A surface without any thickness would be endless
        private const double SmallestPiece = 0.0000001;

        // A solid that is not in the list is a powder. For a mole, so there is nothing to change when the volume does
        private Dictionary<Molecule, Pieces> _pieces;

        private readonly struct Pieces
        {
            // In cm² for a mole
            public readonly double Surface;

            // See SolidForm.Dimensions. Between two of them if there are different pieces
            public readonly double Dimensions;

            public Pieces(double surface, double dimensions)
            {
                Surface = surface;
                Dimensions = dimensions;
            }

            public Pieces(Molecule solid, SolidForm form) : this(form.GetSurface(solid), form.Dimensions)
            {
            }
        }

        /// <summary>
        /// Add a solid that is not a powder.
        /// </summary>
        /// <param name="moles"> For a liter, more than 0 </param>
        public void AddSolid(Molecule solid, float moles, SolidForm form)
        {
            AddMoles(solid, moles, form, out _);
            DisturbEquilibrium();
        }

        /// <returns> In cm² for a liter of the Mixture </returns>
        public double GetSurface(Molecule solid)
        {
            return GetMoles(solid) * GetPieces(solid).Surface;
        }

        /// <summary>
        /// How easily something that is dissolved gets to the surface, compared to the speed at which it moves. In 1/cm: it
        /// gets to small grains from all sides, and has to go through the still water at large pieces. Stirring makes that thinner.
        /// </summary>
        internal double GetReach(Molecule solid)
        {
            return 1 / GetLayerWidth() + 2 / GetDiameter(solid);
        }

        /// <summary> Of a grain with this surface, in cm </summary>
        private double GetDiameter(Molecule solid)
        {
            return 6 * SolidForm.GetMolarVolume(solid) / GetPieces(solid).Surface;
        }

        private Pieces GetPieces(Molecule solid)
        {
            return _pieces != null && _pieces.TryGetValue(solid, out var pieces) ? pieces : new Pieces(solid, SolidForm.Powder);
        }

        /// <param name="before"> How much of the solid there was, in moles </param>
        /// <param name="added"> In moles too. If it is negative, all the pieces become smaller </param>
        /// <param name="form"> The one of the new pieces </param>
        private void ChangePieces(Molecule solid, float before, float added, SolidForm form)
        {
            if (added == 0 || before + added <= 0) return;
            if (added > 0)
            {
                SetPieces(solid, Join(before, GetPieces(solid), added, new Pieces(solid, form)));
                return;
            }

            var pieces = GetPieces(solid);
            //Note: the surface of a foil stays the same until it is gone, so there is more of it for a mole
            var surface = pieces.Surface * Math.Pow(before / (double)(before + added), 1 / pieces.Dimensions);
            SetPieces(solid, new Pieces(Math.Min(surface, SolidForm.GetMolarVolume(solid) / SmallestPiece), pieces.Dimensions));
        }

        private static Pieces Join(double moles, Pieces pieces, double otherMoles, Pieces other)
        {
            if (moles <= 0) return other;
            var part = otherMoles / (moles + otherMoles);
            return new Pieces(pieces.Surface + (other.Surface - pieces.Surface) * part,
                pieces.Dimensions + (other.Dimensions - pieces.Dimensions) * part);
        }

        private void SetPieces(Molecule solid, Pieces pieces)
        {
            (_pieces ??= new Dictionary<Molecule, Pieces>())[solid] = pieces;
        }

        private void CopyPieces(Mixture other)
        {
            _pieces = other._pieces == null ? null : new Dictionary<Molecule, Pieces>(other._pieces);
        }
    }
}
