using System;
using System.Collections.Generic;
using com.ethnicthv.chemlab.engine.molecule;

namespace com.ethnicthv.chemlab.engine.mixture
{
    // How large the pieces of the solids are, as only their surface reacts
    public partial class Mixture
    {
        // In cm. What is put into a Mixture is a powder with grains of this size, as nothing tells more about it
        private const double GrainSize = 0.01;

        // Compared to a whole grain. The solids that a reaction makes are much finer, about a thousandth of a millimeter
        private const float NewGrainPart = 0.000001F;

        private const double CubicCentimetersPerLiter = 1000;

        // What is left of a grain compared to a whole one, the same for all grains of a solid. A solid that is not in the
        // list has whole grains. It does not depend on the volume, so there is nothing to change when that does
        private Dictionary<Molecule, float> _grainParts;

        /// <returns> How much is left of each grain, 1 for a whole one </returns>
        public float GetGrainPart(Molecule solid)
        {
            return _grainParts != null && _grainParts.TryGetValue(solid, out var part) ? part : 1;
        }

        /// <returns> In cm² for a liter of the Mixture </returns>
        public double GetSurface(Molecule solid)
        {
            var volume = GetMoles(solid) / solid.GetPureConcentration() * CubicCentimetersPerLiter;
            return volume * 6 / (GrainSize * Math.Pow(GetGrainPart(solid), 1 / 3.0));
        }

        /// <param name="before"> How much of the solid there was, in moles </param>
        /// <param name="added"> In moles too. If it is negative, all the grains become smaller </param>
        /// <param name="part"> How large the new grains are </param>
        private void ChangeGrains(Molecule solid, float before, float added, float part)
        {
            var after = before + added;
            if (after <= 0) return;

            var oldPart = GetGrainPart(solid);
            SetGrainPart(solid, added < 0 ? oldPart * after / before : after / (before / oldPart + added / part));
        }

        private void SetGrainPart(Molecule solid, float part)
        {
            if (part >= 1)
            {
                _grainParts?.Remove(solid);
                return;
            }

            //Note: never 0, as it divides
            (_grainParts ??= new Dictionary<Molecule, float>())[solid] = Math.Max(part, float.Epsilon * 1E10F);
        }

        private void CopyGrains(Mixture other)
        {
            _grainParts = other._grainParts == null ? null : new Dictionary<Molecule, float>(other._grainParts);
        }
    }
}
