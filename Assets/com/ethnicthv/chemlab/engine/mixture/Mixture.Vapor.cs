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
        /// them back, as Raoult found. Concentrated hydrochloric acid fumes too. Nothing comes back, as the air of the room is always dry.
        /// </summary>
        /// <param name="taken"> See <see cref="LoseGas"/> </param>
        private void Evaporate(float seconds, Action<Molecule, float> taken, double depth)
        {
            _dryingSeconds += seconds;
            if (_dryingSeconds < DryingInterval) return;
            (seconds, _dryingSeconds) = (_dryingSeconds, 0);

            _vapor ??= new List<(Molecule, float)>();
            _vapor.Clear();
            var fumes = 0.0;
            FindVapor((molecule, pressure, moles) =>
            {
                //Note: a dense gas above the liquid holds the vapor back. As much leaves every second, until there is less left of it
                var lost = Math.Min(moles, pressure / (GasVolume * _temperature) / _pressure * VaporSpeed / depth * seconds);
                if (lost <= 0) return;
                if (molecule == Molecules.HydrochloricAcid) fumes = lost;
                else _vapor.Add((molecule, (float)lost));
            });

            foreach (var (molecule, moles) in _vapor)
            {
                taken?.Invoke(molecule, moles);
                AddMoles(molecule, -moles, out _);
                Heat(-moles * molecule.GetLatentHeat());
                _equilibrium = false;
            }

            if (fumes <= 0) return;
            taken?.Invoke(Molecules.HydrochloricAcid, (float)fumes);
            var heat = AcidFumes.GetEnthalpy(GetFumingMolality()) * 1000;
            AddMoles(Molecules.Proton, (float)-fumes, out _);
            AddMoles(Molecules.Chloride, (float)-fumes, out _);
            Heat((float)(-fumes * heat));
            _equilibrium = false;
        }

        /// <summary>
        /// The vapor and the dissolved gases right above the liquid, where nothing blew them away yet. If
        /// <see cref="GasDanger.GetBurnable"/> of it is 1 or more, a flame at an open vessel sets it on fire.
        /// </summary>
        /// <returns> In moles for a liter of the air. The air itself is not in it </returns>
        public Dictionary<Molecule, float> GetVapor()
        {
            var vapor = new Dictionary<Molecule, float>();
            FindVapor((molecule, pressure, _) => Add(molecule, pressure));
            var waterVolume = GetWaterVolume();
            if (waterVolume <= 0) return vapor;

            foreach (var (molecule, moles) in _mixtureComposition)
            {
                if (moles <= 0 || !molecule.IsSolubleGas || !Equilibrium.IsGas(molecule, this)) continue;
                var most = molecule.GetGasSolubility(_temperature) * waterVolume;
                if (most > 0) Add(molecule, moles / most);
            }

            return vapor;

            void Add(Molecule molecule, double pressure)
            {
                if (pressure > 0) vapor[molecule] = (float)(Math.Min(pressure, _pressure) / (GasVolume * _temperature));
            }
        }

        /// <summary>
        /// Find how much each liquid wants to become a gas. Of oil and water only the upper one touches the air.
        /// </summary>
        /// <param name="found"> Gets the molecule, its pressure in atmospheres and the moles that touch the air, for a liter </param>
        private void FindVapor(Action<Molecule, double, double> found)
        {
            FindActivities(Layer.Upper);
            foreach (var liquid in _liquids) found(liquid.Molecule, liquid.GetPressure(_temperature), liquid.Moles);
        }

        // In moles for a kilogram of water, as if there were as many protons as chloride
        private double GetFumingMolality()
        {
            var protons = GetMoles(Molecules.Proton);
            if (protons <= 0) return 0;
            var kilograms = GetWaterKilograms();
            return kilograms <= 0 ? 0 : Math.Sqrt((double)protons * GetMoles(Molecules.Chloride)) / kilograms;
        }

        // Only what is still a liquid
        private double GetWaterKilograms()
        {
            var water = GetMoles(Molecules.Water);
            return water <= 0 ? 0 : water * (1.0 - _states[Molecules.Water]) * Molecules.Water.GetMass() / 1000;
        }
    }
}
