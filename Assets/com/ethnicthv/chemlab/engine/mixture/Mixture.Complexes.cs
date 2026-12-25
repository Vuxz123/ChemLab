using System;
using com.ethnicthv.chemlab.engine.molecule;

namespace com.ethnicthv.chemlab.engine.mixture
{
    public partial class Mixture
    {
        private const int ComplexSteps = 50;

        /// <summary>
        /// Let the metal ions take ammonia or give it back. That is done at once, as it takes much less than a tick.
        /// </summary>
        private void RunComplexes()
        {
            if (_check.Complexes.Count == 0) return;
            var waterVolume = GetWaterVolume();
            if (waterVolume <= 0) return;

            foreach (var complex in _check.Complexes) RunComplex(complex, waterVolume);
        }

        /// <summary>
        /// The acids share their protons again for each amount that is tried, as they want the same ammonia. The one in the
        /// complex has no proton that it could give, so the sum of the protons stays the same.
        /// </summary>
        private void RunComplex(MetalComplex complex, double waterVolume)
        {
            var protons = CountAcids(out _);
            var water = waterVolume * Molecules.Water.GetPureConcentration();
            var family = _check.Acids.FindIndex(acids => acids.Members[0] == Molecules.Ammonia);
            var ammonia = _familyMoles[family];
            var (metal, held) = ((double)GetMoles(complex.Metal), (double)GetMoles(complex.Complex));
            var constant = complex.GetConstant(_temperature);

            var (low, high) = (-held, Math.Min(metal, ammonia / complex.Count));
            var smallest = SmallestChange * Math.Max(held, high);
            if (smallest <= 0 || (IsTooMuch(Math.Min(smallest, high)) && !IsTooMuch(Math.Max(-smallest, low)))) return;

            for (var i = 0; i < ComplexSteps; i++)
            {
                var middle = (low + high) / 2;
                if (IsTooMuch(middle)) high = middle;
                else low = middle;
            }

            var moles = (low + high) / 2;
            Journal?.Add(complex, moles);
            AddMoles(complex.Metal, (float)-moles, out _);
            AddMoles(complex.Complex, (float)moles, out _);
            _familyMoles[family] = ammonia - complex.Count * moles;
            ShareProtons(protons, water, true);
            Heat((float)(-complex.Enthalpy * 1000.0 * moles));

            bool IsTooMuch(double added)
            {
                _familyMoles[family] = ammonia - complex.Count * added;
                var free = _familyMoles[family] * _check.Acids[family].GetPart(0, FindAcidity(protons, water), GetConstants(family), 0) / waterVolume;
                return held + added > constant * (metal - added) * Math.Pow(free, complex.Count);
            }
        }

        /// <summary>
        /// Do the generated reactions without a speed of their own, as the solids that ammonia or a strong base takes the
        /// metal of.
        /// </summary>
        private void RunFastReactions(float seconds)
        {
            if (_check.FastReactions.Count == 0) return;
            var waterVolume = GetWaterVolume();
            if (waterVolume <= 0) return;

            foreach (var reaction in _check.FastReactions)
            {
                var moles = reaction.FindMoles(this, waterVolume);
                var most = Math.Max(reaction.GetPossibleMoles(this), reaction.GetPossibleMolesBack(this));
                if (Math.Abs(moles) <= SmallestChange * most) continue;

                if (Math.Abs(moles) >= SmallestSolid)
                    moles = moles > 0 ? FindDissolved(reaction, moles, most, seconds) : moles * GetSaltPart(seconds);
                if (moles != 0) React(reaction, moles);
            }
        }
    }
}
