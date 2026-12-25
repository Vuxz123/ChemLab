using System;
using com.ethnicthv.chemlab.engine.molecule;

namespace com.ethnicthv.chemlab.engine.mixture
{
    // Strong acids that leave the water again, see AcidFumes
    public partial class Mixture
    {
        // Acid that boiled out, in moles for a liter and in the order of AcidFumes.All. It is not in the content, as the water there
        // would take it back before somebody calls ReleaseGas. Most Mixtures have none
        private float[] _escapedAcids;

        // Which part of the last layer is an acid with its water, and not something else
        [ThreadStatic] private static double _acidShare;

        /// <summary> As ions, for a liter. As if there were as many protons as the others </summary>
        private double GetAcidIons(AcidFumes acid)
        {
            var protons = GetMoles(Molecules.Proton);
            return protons <= 0 ? 0 : Math.Sqrt((double)protons * GetMoles(acid.Ion));
        }

        // What did not become a gas
        private double GetAcidMolecules(AcidFumes acid)
        {
            if (!acid.IsLiquid) return 0;
            var moles = GetMoles(acid.Acid);
            return moles <= 0 ? 0 : moles * (1.0 - _states[acid.Acid]);
        }

        /// <returns> Of the mass of the acid and the water </returns>
        private double GetAcidPart(AcidFumes acid)
        {
            var grams = (GetAcidIons(acid) + GetAcidMolecules(acid)) * acid.Acid.GetMass();
            return grams <= 0 ? 0 : grams / (grams + GetWaterGrams());
        }

        // Only what is still a liquid
        private double GetWaterGrams()
        {
            var water = GetMoles(Molecules.Water);
            return water <= 0 ? 0 : water * (1.0 - _states[Molecules.Water]) * Molecules.Water.GetMass();
        }

        private void AddAcids()
        {
            foreach (var acid in AcidFumes.All)
            {
                var part = GetAcidPart(acid);
                if (acid.GetPressure(part, _temperature) <= 0) continue;
                var moles = GetAcidMolecules(acid) + Math.Min(GetMoles(Molecules.Proton), GetMoles(acid.Ion));
                _liquids.Add(new LiquidPart { Molecule = acid.Acid, Moles = moles, Acid = acid, AcidPart = part, Activity = _acidShare });
            }
        }

        /// <summary>
        /// Take some of the acid out of the liquid, first what is still a molecule. The heat is for the caller.
        /// </summary>
        private void TakeAcid(AcidFumes acid, double moles)
        {
            var whole = Math.Min(moles, GetAcidMolecules(acid));
            if (whole > 0) _mixtureComposition[acid.Acid] = (float)Math.Max(0, _mixtureComposition[acid.Acid] - whole);
            var ions = moles - whole;
            if (ions <= 0) return;
            _mixtureComposition[Molecules.Proton] = (float)Math.Max(0, _mixtureComposition[Molecules.Proton] - ions);
            _mixtureComposition[acid.Ion] = (float)Math.Max(0, _mixtureComposition[acid.Ion] - ions);
        }

        private bool HasEscapedAcids()
        {
            if (_escapedAcids == null) return false;
            foreach (var moles in _escapedAcids)
            {
                if (moles > 0) return true;
            }

            return false;
        }

        /// <summary>
        /// Take a part of the acid that boiled out back into the liquid.
        /// </summary>
        private void ReturnAcids(double part)
        {
            for (var i = 0; i < (_escapedAcids?.Length ?? 0); i++)
            {
                var (acid, moles) = (AcidFumes.All[i], (float)(_escapedAcids[i] * part));
                if (moles <= 0) continue;
                _escapedAcids[i] = Math.Max(0, _escapedAcids[i] - moles);
                if (acid.IsLiquid && _mixtureComposition.ContainsKey(acid.Acid))
                {
                    _mixtureComposition[acid.Acid] += moles;
                    continue;
                }

                AddMoles(Molecules.Proton, moles, out _);
                AddMoles(acid.Ion, moles, out _);
            }
        }

        private void LetAcidEscape(AcidFumes acid, double moles)
        {
            TakeAcid(acid, moles);
            _escapedAcids ??= new float[AcidFumes.All.Length];
            _escapedAcids[Array.IndexOf(AcidFumes.All, acid)] += (float)moles;
        }

        /// <summary>
        /// Put the acid that boiled out into the gas.
        /// </summary>
        /// <param name="gas"> Made if there is none yet </param>
        /// <param name="volume"> The liters of this for a liter of the gas </param>
        /// <returns> Whether there was any </returns>
        private bool AddEscapedAcids(ref Mixture gas, float volume)
        {
            if (_escapedAcids == null) return false;
            var hasAny = false;
            for (var i = 0; i < _escapedAcids.Length; i++)
            {
                var moles = _escapedAcids[i] * volume;
                if (moles < MinimumGasMoles) continue;
                gas ??= new Mixture { _pressure = _pressure };
                gas.AddMoles(AcidFumes.All[i].Acid, moles, out _);
                gas._states[AcidFumes.All[i].Acid] = 1.0F;
                hasAny = true;
            }

            return hasAny;
        }
    }
}
