using System;
using System.Linq;
using com.ethnicthv.chemlab.engine.molecule;

namespace com.ethnicthv.chemlab.engine.mixture
{
    // What lies undissolved on the bottom
    public partial class Mixture
    {
        /// <summary> In grams per liter, with everything that is in the mixture </summary>
        public float GetMassPerLiter()
        {
            return _mixtureComposition.Concat(_solidMolecules).Sum(entry => entry.Key.GetMass() * entry.Value);
        }

        public bool HasSolids()
        {
            return _solidMolecules.Count > 0;
        }

        /// <summary> The solid that there is the most of, null if there is none </summary>
        public Molecule FindMainSolid()
        {
            return _solidMolecules.OrderByDescending(entry => entry.Key.GetMass() * entry.Value)
                .Select(entry => entry.Key).FirstOrDefault();
        }

        /// <param name="areSalts"> Metals stay in one piece, salts and all other solids are fine </param>
        /// <param name="main"> The one that there is the most of, null if there is none </param>
        /// <returns> In grams per liter </returns>
        public float GetSolidMass(bool areSalts, out Molecule main)
        {
            float total = 0, most = 0;
            main = null;
            foreach (var (solid, moles) in _solidMolecules)
            {
                if (solid.IsMetal == areSalts) continue;
                var grams = solid.GetMass() * moles;
                total += grams;
                if (grams <= most) continue;
                most = grams;
                main = solid;
            }

            return total;
        }

        /// <summary> A copy with only what is above the solids </summary>
        public Mixture CopyWithoutSolids()
        {
            var copy = Copy();
            foreach (var solid in _solidMolecules.Keys) copy._moleculesToRemove.Remove(solid);
            copy._solidMolecules.Clear();
            copy._pieces = null;
            copy.OnMoleculesChanged();
            return copy;
        }

        /// <summary> Change the amount of all solids, as when only the liquid around them becomes less </summary>
        public void ScaleSolids(float factor)
        {
            foreach (var solid in _solidMolecules.Keys.ToList()) _solidMolecules[solid] *= factor;
        }

        /// <returns> How many moles per liter were there to take </returns>
        public float TakeSolid(Molecule solid, float moles)
        {
            if (!_solidMolecules.TryGetValue(solid, out var present)) return 0;

            var taken = Math.Min(moles, present);
            if (taken < present)
            {
                _solidMolecules[solid] = present - taken;
            }
            else
            {
                _solidMolecules.Remove(solid);
                _pieces?.Remove(solid);
                _moleculesToRemove.Remove(solid);
                OnMoleculesChanged();
            }

            DisturbEquilibrium();
            return taken;
        }
    }
}
