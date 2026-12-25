using System;
using System.Collections.Generic;
using com.ethnicthv.chemlab.engine.molecule;

namespace com.ethnicthv.chemlab.engine.mixture
{
    // A liquid leaves slowly even when it is not boiling, as a puddle dries
    public partial class Mixture
    {
        // In cm for a second: how fast the vapor goes away above a liquid that nobody fans. Estimated: an open vessel
        // loses some millimeters of water in a day
        private const double VaporSpeed = 0.2;

        // Of a mole of gas at one atmosphere, in liters for a kelvin
        private const double GasVolume = 0.0820574;

        // In seconds. In a single tick so little dries that it would get lost in the digits of a float
        private const float DryingInterval = 5;

        [ThreadStatic] private static List<(Molecule, float)> _vapor;

        private float _dryingSeconds;

        /// <summary>
        /// Let the liquids go into the air above, each as much as its vapor pressure says. Salts and other molecules in the way hold
        /// them back, as Raoult found. Nothing comes back, as the air of the room is always dry.
        /// </summary>
        /// <param name="taken"> See <see cref="LoseGas"/> </param>
        private void Evaporate(float seconds, Action<Molecule, float> taken, double depth)
        {
            _dryingSeconds += seconds;
            if (_dryingSeconds < DryingInterval) return;
            (seconds, _dryingSeconds) = (_dryingSeconds, 0);

            var particles = 0.0;
            foreach (var (molecule, moles) in _mixtureComposition)
            {
                if (moles > 0 && _states[molecule] < 1) particles += moles;
            }

            if (particles <= 0) return;

            _vapor ??= new List<(Molecule, float)>();
            _vapor.Clear();
            foreach (var (molecule, moles) in _mixtureComposition)
            {
                //Note: what is dissolved in the water is done by LoseGas, and what boils leaves as bubbles
                if (moles <= 0 || molecule.IsSolubleGas || molecule.IsIon() || _states[molecule] >= 1 || Equilibrium.IsGas(molecule, this)) continue;

                var pressure = molecule.GetVaporPressure(_temperature);
                //Note: a dense gas above the liquid holds the vapor back
                var vapor = moles / particles * pressure / (GasVolume * _temperature) / _pressure;
                //Note: as much leaves every second, until there is less left of it in the liquid
                var lost = Math.Min(moles, vapor * VaporSpeed / depth * seconds);
                if (lost > 0) _vapor.Add((molecule, (float)lost));
            }

            foreach (var (molecule, moles) in _vapor)
            {
                taken?.Invoke(molecule, moles);
                AddMoles(molecule, -moles, out _);
                Heat(-moles * molecule.GetLatentHeat());
                _equilibrium = false;
            }
        }

    }
}
