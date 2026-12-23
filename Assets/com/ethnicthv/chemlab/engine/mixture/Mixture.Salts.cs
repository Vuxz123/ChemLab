using System;
using com.ethnicthv.chemlab.engine.molecule;

namespace com.ethnicthv.chemlab.engine.mixture
{
    public partial class Mixture
    {
        // The part of the way to the equilibrium that is done in a tick
        private const double SaltSpeed = 0.1;

        // Smaller changes, compared to the dissolved ions, are only rounding errors
        private const double SaltPrecision = 0.000001;

        // In moles for a liter, what is left of a solid dissolves at once
        private const double SmallestSolid = 0.00001;

        // The ions that are left without water, compared to the solid. They come from rounding errors too
        private const double SmallestRest = 0.0001;

        /// <summary>
        /// Dissolve the solid salts and make solids of the ions that the water cannot hold.
        /// </summary>
        private void RunSalts()
        {
            var salts = _check.Salts;
            if (salts.Count == 0) return;

            var water = GetMoles(Molecules.Water);
            var waterVolume = water <= 0.0F
                ? 0.0
                : water * (1.0 - _states[Molecules.Water]) / Molecules.Water.GetPureConcentration();
            if (waterVolume <= 0.0)
            {
                CrystallizeAll();
                return;
            }

            foreach (var salt in salts)
            {
                var moles = salt.FindMolesToDissolve(this, waterVolume);
                if (Math.Abs(moles) <= SaltPrecision * salt.GetPossibleMoles(this)) continue;

                var isLastPart = moles > 0 && moles >= GetMoles(salt.Salt) && moles < SmallestSolid;
                Dissolve(salt, isLastPart ? moles : moles * SaltSpeed);
            }

            foreach (var exchange in _check.SaltExchanges)
            {
                var moles = exchange.FindMolesToChange(this, waterVolume);
                if (moles <= SaltPrecision * GetMoles(exchange.From.Salt)) continue;

                if (moles >= SmallestSolid) moles *= SaltSpeed;
                var (from, to) = (exchange.From, exchange.To);
                AddMoles(from.Salt, (float)-moles, out _);
                AddMoles(from.Parts[exchange.Leaving], (float)(moles * from.Counts[exchange.Leaving]), out _);
                AddMoles(to.Parts[exchange.Entering],
                    (float)(-moles * exchange.Ratio * to.Counts[exchange.Entering]), out _);
                AddMoles(to.Salt, (float)(moles * exchange.Ratio), out _);
            }
        }

        private void Dissolve(SaltBalance salt, double moles)
        {
            AddMoles(salt.Salt, (float)-moles, out _);
            for (var i = 0; i < salt.Parts.Length; i++)
            {
                AddMoles(salt.Parts[i], (float)(moles * salt.Counts[i]), out _);
            }
        }

        /// <summary>
        /// Without water, there is nothing that can hold the ions.
        /// </summary>
        private void CrystallizeAll()
        {
            foreach (var salt in _check.Salts)
            {
                var moles = salt.GetPossibleMoles(this);
                if (moles > 0) Dissolve(salt, -moles);
            }

            foreach (var salt in _check.Salts)
            {
                var smallest = GetMoles(salt.Salt) * SmallestRest;
                foreach (var part in salt.Parts)
                {
                    var rest = GetMoles(part);
                    if (rest > 0 && rest < smallest && part.IsIon()) AddMoles(part, -rest, out _);
                }
            }
        }
    }
}
