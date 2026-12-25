using System;
using com.ethnicthv.chemlab.engine.molecule;
using com.ethnicthv.chemlab.engine.reaction;

namespace com.ethnicthv.chemlab.engine.mixture
{
    public partial class Mixture
    {
        private const double AcidityPrecision = 1E-11;
        private const double LowestAcidity = 1E-20;
        private const double HighestAcidity = 1E12;

        // In moles per liter
        private const double LeastWaterForPH = 5;

        // [H+][OH-] in water at 25 degrees
        private const double WaterProduct = 1E-14;

        // In kJ for a mole of water that becomes a proton and a hydroxide
        internal const double WaterEnthalpy = 55.8;

        // Of a family in much water. Less than that would only be one more thing to calculate
        private const double SmallestAcidPart = 1E-5;
        private const double SmallestDryAcidPart = 1E-9;

        // Of a family. A gas that is only a small part of it stays in the water
        private const double DissolvedGasPart = 0.02;

        // Smaller changes, compared to all of the acids, are only rounding errors
        private const double SmallestAcidChange = 5E-7;

        //Note: how many moles there are of each family. One for each thread, as Mixtures are simulated in parallel
        [ThreadStatic] private static double[] _familyMoles;

        // Of each family at the temperature of the Mixture
        [ThreadStatic] private static double[] _familyConstants;
        [ThreadStatic] private static double _waterProduct;

        /// <summary>
        /// [H+][OH-] in water. Hot water has more of both, so it is neutral at a lower pH.
        /// </summary>
        /// <param name="temperature"> in kelvins </param>
        public static double GetWaterProduct(double temperature)
        {
            return ReactionEnergy.ChangeConstant(WaterProduct, WaterEnthalpy, temperature);
        }

        private static ReadOnlySpan<double> GetConstants(int family)
        {
            return new ReadOnlySpan<double>(_familyConstants, family * AcidFamily.MaxMembers, AcidFamily.MaxMembers);
        }

        /// <summary>
        /// Give the protons to the bases that hold them best. That is done at once, as it takes much less than a tick.
        /// </summary>
        private void RunAcids()
        {
            var families = _check.Acids;
            var (proton, hydroxide) = ((double)GetMoles(Molecules.Proton), (double)GetMoles(Molecules.Hydroxide));
            if (families.Count == 0 && (proton <= 0 || hydroxide <= 0)) return;

            var protons = CountAcids(out var hasIons);
            //Note: without water, a molecule keeps its proton
            var water = GetWaterVolume() * Molecules.Water.GetPureConcentration();
            if (water <= 0 && !hasIons) return;

            ShareProtons(protons, water, false);
        }

        /// <summary>
        /// Find how many moles there are of each family, and how strong they are at this temperature.
        /// </summary>
        /// <returns> The protons that all of them hold, with the free ones and without the ones that hydroxide takes </returns>
        private double CountAcids(out bool hasIons)
        {
            var families = _check.Acids;
            var (proton, hydroxide) = ((double)GetMoles(Molecules.Proton), (double)GetMoles(Molecules.Hydroxide));
            var protons = proton - hydroxide;
            hasIons = proton > 0 || hydroxide > 0;
            if (_familyMoles == null || _familyMoles.Length < families.Count) _familyMoles = new double[families.Count + 8];
            if (_familyConstants == null || _familyConstants.Length < families.Count * AcidFamily.MaxMembers)
                _familyConstants = new double[(families.Count + 8) * AcidFamily.MaxMembers];
            _waterProduct = GetWaterProduct(_temperature);
            for (var f = 0; f < families.Count; f++)
            {
                var family = families[f];
                _familyMoles[f] = 0;
                family.FindConstants(_temperature, new Span<double>(_familyConstants, f * AcidFamily.MaxMembers, AcidFamily.MaxMembers));
                for (var i = 0; i < family.Members.Length; i++)
                {
                    var moles = GetMoles(family.Members[i]);
                    _familyMoles[f] += moles;
                    protons += i * (double)moles;
                    hasIons |= moles > 0 && family.Members[i].IsIon();
                }
            }

            return protons;
        }

        /// <param name="protons"> See <see cref="CountAcids"/> </param>
        /// <param name="hasChanged"> Whether the moles of a family are not the ones of its members anymore </param>
        private void ShareProtons(double protons, double water, bool hasChanged)
        {
            var families = _check.Acids;
            var (proton, hydroxide) = ((double)GetMoles(Molecules.Proton), (double)GetMoles(Molecules.Hydroxide));
            var all = Math.Abs(proton - hydroxide);
            for (var f = 0; f < families.Count; f++) all += _familyMoles[f];
            if (all <= 0) return;

            var acidity = FindAcidity(protons, water);
            var free = protons;
            //Note: with little water, there is no place for the protons of the smallest parts
            var smallestPart = water > all ? SmallestAcidPart : SmallestDryAcidPart;
            //Note: once it is dry, the rest has to become ions again before they crystallize
            var smallestChange = water > 0 ? SmallestAcidChange * all : 0;
            for (var f = 0; f < families.Count; f++)
            {
                var family = families[f];
                for (var i = 0; i < family.Members.Length; i++)
                {
                    var moles = _familyMoles[f] * family.GetPart(i, acidity, GetConstants(f), smallestPart);
                    free -= i * moles;
                    hasChanged |= Math.Abs(moles - GetMoles(family.Members[i])) > smallestChange;
                }
            }

            if (Math.Abs(free) < SmallestAcidChange * all) free = 0;
            hasChanged |= Math.Abs(free - (proton - hydroxide)) > smallestChange || (proton > 0 && hydroxide > 0);

            if (hasChanged) ChangeAcids(acidity, smallestPart, free, hydroxide);
            KeepDissolvedGas();
        }

        /// <summary>
        /// How acidic the liquid is. The acids and bases are taken as they are once they have shared their protons.
        /// </summary>
        /// <returns> Whether there is enough water for a pH </returns>
        public bool TryGetPH(out float ph)
        {
            ph = (float)(-Math.Log10(GetWaterProduct(_temperature)) / 2);
            var water = GetWaterVolume() * Molecules.Water.GetPureConcentration();
            if (water < LeastWaterForPH) return false;
            if (!_isMixtureChecked) CheckMixture();

            var protons = CountAcids(out _);
            var all = Math.Abs((double)GetMoles(Molecules.Proton) - GetMoles(Molecules.Hydroxide));
            for (var f = 0; f < _check.Acids.Count; f++) all += _familyMoles[f];
            if (all > 0) ph = (float)-Math.Log10(FindAcidity(protons, water));
            return true;
        }

        private void ChangeAcids(double acidity, double smallestPart, double free, double hydroxide)
        {
            var newHydroxide = Math.Max(0, -free);
            var water = hydroxide - newHydroxide;
            var enthalpy = -WaterEnthalpy * water;
            Journal?.AddWater(water);
            for (var f = 0; f < _check.Acids.Count; f++)
            {
                var family = _check.Acids[f];
                // Of this member and the ones with more protons
                var gained = 0.0;
                for (var i = family.Members.Length - 1; i >= 0; i--)
                {
                    var added = _familyMoles[f] * family.GetPart(i, acidity, GetConstants(f), smallestPart) - GetMoles(family.Members[i]);
                    SetFluid(family.Members[i], added);
                    water += added * family.GetWater(i);
                    enthalpy += added * family.GetEnthalpy(i);
                    gained += added;
                    if (i > 0) Journal?.Add(family.GetPair(i), -gained);
                }
            }

            SetFluid(Molecules.Proton, Math.Max(0, free) - GetMoles(Molecules.Proton));
            SetFluid(Molecules.Hydroxide, newHydroxide - hydroxide);
            SetFluid(Molecules.Water, water);
            Heat((float)(-enthalpy * 1000.0));

            void SetFluid(Molecule molecule, double added)
            {
                if (added != 0) AddMoles(molecule, (float)added, out _);
            }
        }

        /// <summary>
        /// Find where all of the protons have a place. In much water, the acidity is the concentration of the free ones.
        /// </summary>
        private double FindAcidity(double protons, double water)
        {
            var (low, high) = (LowestAcidity, HighestAcidity);
            while (high > low * (1 + AcidityPrecision))
            {
                var middle = Math.Sqrt(low * high);
                if (CountProtons(middle, water) > protons) high = middle;
                else low = middle;
            }

            return Math.Sqrt(low * high);
        }

        private double CountProtons(double acidity, double water)
        {
            var pureWater = (double)Molecules.Water.GetPureConcentration();
            //Note: each free proton needs a molecule of water, so a concentrated acid keeps the most of them
            var protons = water * acidity / (pureWater + acidity) - water / pureWater * _waterProduct / acidity;
            for (var f = 0; f < _check.Acids.Count; f++) protons += _familyMoles[f] * _check.Acids[f].GetProtons(acidity, GetConstants(f));
            return protons;
        }

        private void KeepDissolvedGas()
        {
            for (var f = 0; f < _check.Acids.Count; f++)
            {
                var most = _familyMoles[f] * DissolvedGasPart;
                foreach (var member in _check.Acids[f].Members)
                {
                    //Note: these are done with all of the other gases
                    if (member.IsSolubleGas || member.BoilsWithOthers || GetBoilingPoint(member) >= _temperature) continue;
                    var moles = GetMoles(member);
                    if (moles > 0 && moles < most) _states[member] = 0.0F;
                }
            }
        }
    }
}
