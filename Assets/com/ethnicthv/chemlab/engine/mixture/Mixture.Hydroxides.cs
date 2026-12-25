using System;
using com.ethnicthv.chemlab.engine.molecule;

namespace com.ethnicthv.chemlab.engine.mixture
{
    public partial class Mixture
    {
        /// <summary>
        /// Dissolve a solid hydroxide or make it. The acids and bases take or give the hydroxide while that happens, as there
        /// is too little of it in the water to wait for them: vinegar would need hours for copper hydroxide.
        /// </summary>
        /// <remarks>
        /// Iron(III), aluminum and chromium(III) lose a proton in water, and both of their ions make the solid. They take as much
        /// hydroxide as the bases can give. Without a base the water only gets sour: it would need days to become cloudy.
        /// </remarks>
        /// <returns> Whether it is done. Without ammonia, a solid only appears from the hydroxide that is already there, as
        /// the salts of copper and iron would fall out of clear water otherwise </returns>
        private bool RunHydroxide(Equilibrium salt, double waterVolume, float seconds)
        {
            var hydroxides = 0;
            // Of the metal, if it loses a proton in water
            var family = -1;
            var dissolved = double.MaxValue;
            foreach (var (molecule, count) in salt.Products)
            {
                if (molecule == Molecules.Hydroxide) hydroxides = count;
                else
                {
                    dissolved = Math.Min(dissolved, GetMoles(molecule) / (double)count);
                    if (family < 0) family = _check.Acids.FindIndex(acids => acids.Metal == molecule);
                }
            }

            var protons = CountAcids(out _);
            var metals = family < 0 ? 0 : _familyMoles[family];
            if (family >= 0) dissolved = metals;
            var solid = salt.GetPossibleMoles(this);
            var smallest = SmallestChange * Math.Max(solid, dissolved);
            if (smallest <= 0) return true;

            var water = waterVolume * Molecules.Water.GetPureConcentration();
            var constant = salt.Reactants[0].Molecule.GetSolubilityProduct(_temperature);
            var given = family < 0 ? GetMoles(Molecules.Ammonia) : GetSpareHydroxide(protons);
            var (low, high) = (-Math.Min(dissolved, given / hydroxides), solid);
            if (IsTooMuch(Math.Min(smallest, high)))
            {
                if (!IsTooMuch(-Math.Min(smallest, dissolved))) return true;
                if (low == 0 && IsTooMuch(0)) return family >= 0;
            }

            var moles = high;
            if (IsTooMuch(high))
            {
                for (var i = 0; i < ComplexSteps; i++)
                {
                    var middle = (low + high) / 2;
                    if (IsTooMuch(middle)) high = middle;
                    else low = middle;
                }

                moles = (low + high) / 2;
            }

            if (Math.Abs(moles) <= smallest) return true;
            var isLastPart = moles > 0 && moles >= solid && moles < Math.Max(SmallestSolid, SmallestSolidPart * dissolved);
            if (!isLastPart) moles = moles > 0 ? FindDissolved(salt, moles, Math.Max(solid, dissolved), seconds) : moles * GetSaltPart(seconds);
            if (moles == 0) return true;

            Journal?.Add(salt, moles);
            foreach (var (molecule, count) in salt.Reactants) AddMoles(molecule, (float)(-moles * count), out _);
            foreach (var (molecule, count) in salt.Products)
            {
                if (molecule != Molecules.Hydroxide && family < 0) AddMoles(molecule, (float)(moles * count), out _);
            }

            var energy = salt.Enthalpy * moles;
            if (moles > 0) AddMoles(Molecules.Hydroxide, (float)(moles * hydroxides), out _);
            else
            {
                //Note: the hydroxide comes from the water, and the protons that are left go to the bases
                AddMoles(Molecules.Water, (float)(moles * hydroxides), out _);
                AddMoles(Molecules.Proton, (float)(-moles * hydroxides), out _);
                energy -= WaterEnthalpy * moles * hydroxides;
                Journal?.AddWater(moles * hydroxides);
            }

            //Note: after the protons, as it can take some of them
            if (family >= 0) energy += AddMetal(_check.Acids[family], moles);
            Heat((float)(-energy * 1000.0));
            RunAcids();
            return true;

            bool IsTooMuch(double added)
            {
                if (family >= 0) return IsTooMuchMetal(added);
                var hydroxide = _waterProduct / FindAcidity(protons - hydroxides * added, water);
                var product = Math.Pow(hydroxide, hydroxides);
                foreach (var (molecule, count) in salt.Products)
                {
                    if (molecule != Molecules.Hydroxide)
                        product *= Math.Pow(Math.Max(0, GetMoles(molecule) + count * added) / waterVolume, count);
                }

                return product > constant;
            }

            //Note: the ion that dissolves still has its proton
            bool IsTooMuchMetal(double added)
            {
                var acids = _check.Acids[family];
                _familyMoles[family] = Math.Max(0, metals + added);
                var acidity = FindAcidity(protons + (acids.SourMember - hydroxides) * added, water);
                var ions = _familyMoles[family] * acids.GetPart(acids.SourMember, acidity, GetConstants(family), 0);
                return ions / waterVolume * Math.Pow(_waterProduct / acidity, hydroxides) > constant;
            }
        }

        /// <summary>
        /// How much hydroxide the bases can give, with the one that the metal ions already took. It is 0 if there are only salts of
        /// these metals, and negative with an acid.
        /// </summary>
        /// <param name="protons"> See <see cref="CountAcids"/> </param>
        private double GetSpareHydroxide(double protons)
        {
            var most = 0.0;
            var all = 0.0;
            for (var f = 0; f < _check.Acids.Count; f++)
            {
                most += _check.Acids[f].SourMember * _familyMoles[f];
                all += _familyMoles[f];
            }

            var spare = most - protons;
            return spare <= SmallestAcidChange * all ? 0 : spare;
        }

        /// <summary>
        /// Add the ions of a metal, or take them for a solid. Then the ones without a proton go first, if there are too few others.
        /// </summary>
        /// <returns> The heat of the protons in kJ </returns>
        private double AddMetal(AcidFamily acids, double moles)
        {
            var others = Math.Max(0, -moles - GetMoles(acids.Metal));
            AddMoles(acids.Metal, (float)(moles + others), out _);
            if (others <= 0) return 0;

            var pair = acids.GetPair(acids.SourMember);
            AddMoles(pair.Base, (float)-others, out _);
            AddMoles(Molecules.Proton, (float)-others, out _);
            AddMoles(Molecules.Water, (float)(others * pair.Water), out _);
            Journal?.Add(pair, -others);
            return -pair.Enthalpy * others;
        }
    }
}
