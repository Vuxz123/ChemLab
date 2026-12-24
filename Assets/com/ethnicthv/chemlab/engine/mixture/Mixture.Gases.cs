using System;
using System.Collections.Generic;
using com.ethnicthv.chemlab.engine.molecule;

namespace com.ethnicthv.chemlab.engine.mixture
{
    public partial class Mixture
    {
        [ThreadStatic] private static List<(Molecule, float)> _lostGas;

        // A little more than the water holds is only a rounding error
        private const double GasPrecision = 0.0001;

        // In moles for a liter and a second, for a gas that is as strong in the water as the pure gas above it. Soda water is
        // flat after some minutes, but ammonia smells for days
        private const double SurfaceRate = 0.0001;

        // Compared to the pure gas. The air above the water has about this much of it
        private const double AirPart = 0.01;

        /// <summary>
        /// Lead a gas into this Mixture. What the water cannot hold leaves again with the next tick.
        /// </summary>
        /// <param name="gas"> It does not change </param>
        /// <param name="gasVolume"> The liters of the gas </param>
        /// <param name="volume"> The liters of this Mixture </param>
        public void AddGas(Mixture gas, float gasVolume, float volume)
        {
            var hasWater = GetWaterVolume() > 0;
            var heat = 0.0;
            foreach (var (molecule, concentration) in gas._mixtureComposition)
            {
                var moles = concentration * gasVolume / volume;
                if (moles <= 0) continue;

                heat += moles * molecule.GetMolarHeatCapacity() * (gas._temperature - _temperature);
                if (molecule.GetBoilingPoint() >= _temperature) heat += moles * molecule.GetLatentHeat();
                else if (hasWater) heat -= moles * molecule.GasDissolutionEnthalpy * 1000.0;
                AddMoles(molecule, moles, out _);
            }

            Heat((float)heat);
            _equilibrium = false;
        }

        /// <summary>
        /// Let some of the dissolved gas go into the air above the water, without bubbles.
        /// </summary>
        public void LoseGas(float seconds)
        {
            var waterVolume = GetWaterVolume();
            if (waterVolume <= 0) return;

            _lostGas ??= new List<(Molecule, float)>();
            _lostGas.Clear();
            foreach (var (molecule, moles) in _mixtureComposition)
            {
                if (!molecule.IsSolubleGas || !Equilibrium.IsGas(molecule, this) || moles <= 0) continue;

                var most = molecule.GetGasSolubility(_temperature) * waterVolume;
                if (moles <= most * AirPart) continue;
                var strength = most > 0 ? Math.Min(1, moles / most) : 1;
                _lostGas.Add((molecule, (float)Math.Min(moles, SurfaceRate * seconds * (strength - AirPart))));
            }

            foreach (var (molecule, moles) in _lostGas)
            {
                AddMoles(molecule, -moles, out _);
                Heat((float)(molecule.GasDissolutionEnthalpy * 1000.0 * moles));
                _equilibrium = false;
            }
        }

        /// <summary>
        /// The reactions count the heat of a gas that stays in the water, so the one that leaves takes some of it back.
        /// </summary>
        private void DissolveGases()
        {
            var heat = SetGasStates();
            if (heat == 0) return;

            Heat((float)heat);
            //Note: there is less of it after this tick, so the reactions with it go on
            _equilibrium = false;
        }

        /// <summary>
        /// Keep in the water as much of each gas as it can hold.
        /// </summary>
        /// <returns> The heat of the gas that leaves, for a liter </returns>
        private double SetGasStates()
        {
            var waterVolume = GetWaterVolume();
            if (waterVolume <= 0) return 0;

            var heat = 0.0;
            foreach (var (molecule, moles) in _mixtureComposition)
            {
                if (!molecule.IsSolubleGas || !Equilibrium.IsGas(molecule, this) || moles <= 0) continue;

                var most = molecule.GetGasSolubility(_temperature) * waterVolume;
                var gasPart = moles <= most * (1 + GasPrecision) ? 0 : 1 - most / moles;
                _states[molecule] = (float)gasPart;
                heat += moles * gasPart * molecule.GasDissolutionEnthalpy * 1000.0;
            }

            return heat;
        }
    }
}
