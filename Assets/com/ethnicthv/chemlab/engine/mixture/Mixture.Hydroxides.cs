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
        /// <returns> Whether it is done. Without ammonia, a solid only appears from the hydroxide that is already there, as
        /// the salts of copper and iron would fall out of clear water otherwise </returns>
        private bool RunHydroxide(Equilibrium salt, double waterVolume, double part)
        {
            var hydroxides = 0;
            var dissolved = double.MaxValue;
            foreach (var (molecule, count) in salt.Products)
            {
                if (molecule == Molecules.Hydroxide) hydroxides = count;
                else dissolved = Math.Min(dissolved, GetMoles(molecule) / (double)count);
            }

            var solid = salt.GetPossibleMoles(this);
            var smallest = SmallestChange * Math.Max(solid, dissolved);
            if (smallest <= 0) return true;

            var protons = CountAcids(out _);
            var water = waterVolume * Molecules.Water.GetPureConcentration();
            var constant = salt.Reactants[0].Molecule.GetSolubilityProduct(_temperature);
            var (low, high) = (-Math.Min(dissolved, GetMoles(Molecules.Ammonia) / (double)hydroxides), solid);
            if (IsTooMuch(Math.Min(smallest, high)))
            {
                if (!IsTooMuch(-Math.Min(smallest, dissolved))) return true;
                if (low == 0 && IsTooMuch(0)) return false;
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
            if (!isLastPart) moles *= part;

            Journal?.Add(salt, moles);
            foreach (var (molecule, count) in salt.Reactants) AddMoles(molecule, (float)(-moles * count), out _);
            foreach (var (molecule, count) in salt.Products)
            {
                if (molecule != Molecules.Hydroxide) AddMoles(molecule, (float)(moles * count), out _);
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

            Heat((float)(-energy * 1000.0));
            RunAcids();
            return true;

            bool IsTooMuch(double added)
            {
                var hydroxide = _waterProduct / FindAcidity(protons - hydroxides * added, water);
                var product = Math.Pow(hydroxide, hydroxides);
                foreach (var (molecule, count) in salt.Products)
                {
                    if (molecule != Molecules.Hydroxide)
                        product *= Math.Pow(Math.Max(0, GetMoles(molecule) + count * added) / waterVolume, count);
                }

                return product > constant;
            }
        }
    }
}
