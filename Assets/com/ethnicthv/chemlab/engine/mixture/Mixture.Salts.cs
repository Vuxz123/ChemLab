using System;
using com.ethnicthv.chemlab.engine.molecule;

namespace com.ethnicthv.chemlab.engine.mixture
{
    public partial class Mixture
    {
        // The part of the way to the equilibrium that is done in a tick
        private const double SaltSpeed = 0.1;

        // Smaller changes, compared to what is there, are only rounding errors
        private const double SmallestChange = 0.000001;

        // In moles for a liter, what is left of a solid dissolves at once
        private const double SmallestSolid = 0.00001;

        // The ions that are left without water, compared to the solid. They come from rounding errors too
        private const double SmallestRest = 0.0001;

        /// <summary>
        /// Dissolve the solid salts and make solids of the ions that the water cannot hold.
        /// </summary>
        private void RunSalts()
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
                var moles = salt.FindMoles(this, waterVolume);
                if (Math.Abs(moles) <= SmallestChange * salt.GetPossibleMolesBack(this)) continue;

                var isLastPart = moles > 0 && moles >= salt.GetPossibleMoles(this) && moles < SmallestSolid;
                React(salt, isLastPart ? moles : moles * SaltSpeed);
            }

            foreach (var exchange in _check.SaltExchanges)
            {
                //Note: the way back is another exchange
                if (exchange.IsTooFar(this, waterVolume, 0)) continue;

                var moles = exchange.FindMoles(this, waterVolume);
                var (solid, count) = exchange.Reactants[0];
                if (moles * count <= SmallestChange * GetMoles(solid)) continue;

                React(exchange, moles * count < SmallestSolid ? moles : moles * SaltSpeed);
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
            foreach (var (molecule, count) in equilibrium.Reactants) AddMoles(molecule, (float)(-moles * count), out _);
            foreach (var (molecule, count) in equilibrium.Products) AddMoles(molecule, (float)(moles * count), out _);
        }

        /// <summary>
        /// Without water, there is nothing that can hold the ions.
        /// </summary>
        private void CrystallizeAll()
        {
            foreach (var salt in _check.Salts)
            {
                var moles = salt.GetPossibleMolesBack(this);
                if (moles > 0) React(salt, -moles);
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
