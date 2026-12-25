using System;
using System.Collections.Generic;
using com.ethnicthv.chemlab.engine.molecule;

namespace com.ethnicthv.chemlab.engine.mixture
{
    public partial class Mixture
    {
        [ThreadStatic] private static List<(Molecule, float)> _lostGas;

        [ThreadStatic] private static List<(Molecule, float)> _bubbles;

        // In moles for a liter, of the gas. With less there is no steam to be noticed
        private const double SmallestBubbles = 1E-7;
        private const double SmallestGasGrowth = 0.001;

        // How much gas had already taken its steam, in moles for a liter
        private double _wetGas;

        // Near the boiling point there would be more and more steam for the same gas, but then the liquid just boils
        private const double LeastGasInBubbles = 0.02;

        // A little more than the water holds is only a rounding error
        private const double GasPrecision = 0.0001;

        // In cm for a second: how fast a gas goes through the surface of water that nobody stirs. Measured on a lake without wind
        // (0.168 cm for an hour, Crusius and Wanninkhof 2003), and taken for all gases but ammonia
        private const double SurfaceSpeed = 0.168 / 3600;

        // Measured in a tank: https://sjst.psu.ac.th/index.php/article/216/PaperPDFw-Links/download
        private const double AmmoniaSurfaceSpeed = 0.00036;

        // In cm. A Mixture does not know the shape of its glass, unless somebody tells LoseGas
        private const double Depth = 5;

        // The last drops are a thin film
        private const double LeastDepth = 0.01;

        // Compared to the pure gas. The air has this much carbon dioxide, and less of the others
        private const double AirPart = 0.0004;

        private double GetSurfaceSpeed()
        {
            return Interpolate(SurfaceSpeed, SurfaceSpeed * StirredSurfaceSpeed);
        }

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
                if (!BecomesGas(molecule)) heat += moles * molecule.GetLatentHeat();
                else if (hasWater) heat -= moles * molecule.GasDissolutionEnthalpy * 1000.0;
                AddMoles(molecule, moles, out _);
            }

            Heat((float)heat);
            _equilibrium = false;
        }

        /// <summary>
        /// Let some of the dissolved gas and of the liquids go into the air above, without bubbles, and take oxygen from it.
        /// </summary>
        /// <param name="taken"> Called with each molecule that left and its moles for a liter, if somebody wants to know </param>
        /// <param name="depth"> In cm: the volume in cm³ divided by the area of the surface in cm² </param>
        public void LoseGas(float seconds, Action<Molecule, float> taken = null, double depth = Depth)
        {
            depth = Math.Max(depth, LeastDepth);
            Evaporate(seconds, taken, depth);
            var waterVolume = GetWaterVolume();
            if (waterVolume <= 0) return;

            MeetAir(seconds, waterVolume, depth);
            _lostGas ??= new List<(Molecule, float)>();
            _lostGas.Clear();
            foreach (var (molecule, moles) in _mixtureComposition)
            {
                if (!molecule.IsSolubleGas || !Equilibrium.IsGas(molecule, this) || moles <= 0) continue;

                var most = molecule.GetGasSolubility(_temperature, _pressure) * waterVolume;
                if (moles <= most * AirPart) continue;
                //Note: ammonia mostly waits for the air above, so stirring does nothing until the others are as fast
                var speed = molecule == Molecules.Ammonia ? Math.Max(AmmoniaSurfaceSpeed, GetSurfaceSpeed()) : GetSurfaceSpeed();
                var part = 1 - Math.Exp(-speed / depth * seconds);
                //Note: what the water cannot hold leaves as bubbles, see SetGasStates
                _lostGas.Add((molecule, (float)((Math.Min(moles, most) - most * AirPart) * part)));
            }

            foreach (var (molecule, moles) in _lostGas)
            {
                taken?.Invoke(molecule, moles);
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
            FindBubbles();
            if (heat == 0 && _bubbles.Count == 0) return;

            foreach (var (molecule, moles) in _bubbles) heat -= moles * molecule.GetLatentHeat();
            Heat((float)heat);
            //Note: after the heat, or that would make a liquid of it again
            foreach (var (molecule, moles) in _bubbles)
                _states[molecule] = Math.Min(1, _states[molecule] + moles / _mixtureComposition[molecule]);
            //Note: there is less of it after this tick, so the reactions with it go on
            _equilibrium = false;
        }

        /// <summary>
        /// Find the steam in the bubbles of the gas that leaves, as much as the vapor pressure says. That is how water comes over with
        /// ammonia long before it boils. Steam that is already there counts, so gas that nobody takes away does not dry the liquid.
        /// </summary>
        private void FindBubbles()
        {
            _bubbles ??= new List<(Molecule, float)>();
            _bubbles.Clear();
            var gas = 0.0;
            foreach (var (molecule, moles) in _mixtureComposition)
            {
                if (moles > 0 && !molecule.BoilsWithOthers) gas += moles * _states[molecule];
            }

            //Note: gas that is only waiting to be taken has its steam already
            if (gas < SmallestBubbles || gas <= _wetGas * (1 + SmallestGasGrowth))
            {
                _wetGas = Math.Min(_wetGas, gas);
                return;
            }

            _wetGas = gas;

            FindActivities(Layer.Both);
            var steam = 0.0;
            foreach (var liquid in _liquids) steam += liquid.GetPressure(_temperature);
            var left = Math.Max(_pressure - steam, LeastGasInBubbles * _pressure);
            foreach (var liquid in _liquids)
            {
                if (liquid.Acid != null) continue;
                var there = _mixtureComposition[liquid.Molecule] * _states[liquid.Molecule];
                var moles = Math.Min(gas * liquid.GetPressure(_temperature) / left - there, liquid.Moles * BoilingStep);
                if (moles > 0) _bubbles.Add((liquid.Molecule, (float)moles));
            }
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

                var most = molecule.GetGasSolubility(_temperature, _pressure) * waterVolume;
                var gasPart = moles <= most * (1 + GasPrecision) ? 0 : 1 - most / moles;
                _states[molecule] = (float)gasPart;
                heat += moles * gasPart * molecule.GasDissolutionEnthalpy * 1000.0;
            }

            return heat;
        }
    }
}
