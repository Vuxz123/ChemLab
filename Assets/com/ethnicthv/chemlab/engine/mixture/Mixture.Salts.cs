using System;
using com.ethnicthv.chemlab.engine.molecule;

namespace com.ethnicthv.chemlab.engine.mixture
{
    public partial class Mixture
    {
        // The part of the way to the equilibrium that is left after a normal tick. Chosen: a fine salt dissolves in some
        // seconds while it is stirred, and the size of its grains makes no difference yet
        private const double SaltRest = 0.9;

        // Smaller changes, compared to what is there, are only rounding errors
        private const double SmallestChange = 0.000001;

        // In moles for a liter, what is left of a solid dissolves at once
        private const double SmallestSolid = 0.00001;

        // The same, compared to what is already dissolved. In a strong solution, less than that would not be noticed
        private const double SmallestSolidPart = 0.00002;

        // The ions that are left without water, compared to the solid. They come from rounding errors too
        private const double SmallestRest = 0.0001;

        /// <summary>
        /// Dissolve the solid salts and make solids of the ions that the water cannot hold.
        /// </summary>
        /// <param name="part"> Which part of the way to the equilibrium to do </param>
        private void RunSalts(double part)
        {
            if (_check.Salts.Count == 0) return;

            var waterVolume = GetWaterVolume();
            if (waterVolume <= 0.0)
            {
                CrystallizeAll();
                return;
            }

            foreach (var salt in _check.Salts)
            {
                if (SaltEquilibria.IsThinHydroxide(salt) && RunHydroxide(salt, waterVolume, part)) continue;

                var moles = salt.FindMoles(this, waterVolume);
                var dissolved = salt.GetPossibleMolesBack(this);
                if (Math.Abs(moles) <= SmallestChange * dissolved) continue;

                var isLastPart = moles > 0 && moles >= salt.GetPossibleMoles(this) &&
                                 moles < Math.Max(SmallestSolid, SmallestSolidPart * dissolved);
                React(salt, isLastPart ? moles : moles * part);
            }

            foreach (var exchange in _check.SaltExchanges)
            {
                //Note: the way back is another exchange
                if (exchange.IsTooFar(this, waterVolume)) continue;

                var moles = exchange.FindMoles(this, waterVolume);
                var (solid, count) = exchange.Reactants[0];
                if (moles * count <= SmallestChange * GetMoles(solid)) continue;

                React(exchange, moles * count < SmallestSolid ? moles : moles * part);
            }
        }

        /// <summary>
        /// The liquid water in a liter of this Mixture, in liters.
        /// </summary>
        private double GetWaterVolume()
        {
            var water = GetMoles(Molecules.Water);
            if (water <= 0.0F) return 0.0;
            return water * (1.0 - _states[Molecules.Water]) / Molecules.Water.GetPureConcentration();
        }

        private void React(Equilibrium equilibrium, double moles)
        {
            Change(equilibrium, moles);
            Heat((float)(-equilibrium.Enthalpy * 1000.0 * moles));
        }

        private void Change(Equilibrium equilibrium, double moles)
        {
            Journal?.Add(equilibrium, moles);
            foreach (var (molecule, count) in equilibrium.Reactants) AddMoles(molecule, (float)(-moles * count), SolidForm.Precipitate, out _);
            foreach (var (molecule, count) in equilibrium.Products) AddMoles(molecule, (float)(moles * count), SolidForm.Precipitate, out _);
        }

        /// <summary>
        /// Without water, there is nothing that can hold the ions.
        /// </summary>
        private void CrystallizeAll()
        {
            foreach (var salt in _check.Salts)
            {
                var moles = salt.GetPossibleMolesBack(this);
                //Note: without the heat, as it was a part of what the last water needed to boil
                if (moles > 0) Change(salt, -moles);
            }

            foreach (var salt in _check.Salts)
            {
                var smallest = GetMoles(salt.Reactants[0].Molecule) * SmallestRest;
                foreach (var (part, _) in salt.Products)
                {
                    var rest = GetMoles(part);
                    if (rest > 0 && rest < smallest && part.IsIon()) AddMoles(part, -rest, out _);
                }
            }
        }
    }
}
