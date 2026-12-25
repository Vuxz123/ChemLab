using System;
using System.Collections.Generic;
using com.ethnicthv.chemlab.engine.molecule;

namespace com.ethnicthv.chemlab.engine.mixture
{
    public partial class Mixture
    {
        /// <param name="energyDensity"> In J for a liter, negative to cool it </param>
        public void Heat(float energyDensity)
        {
            var capacity = GetVolumetricHeatCapacity();
            if (capacity == 0.0F || energyDensity / capacity == 0.0F) return;

            //Note: something was added since the last tick
            if (!_isMixtureChecked) UpdateNextBoilingPoints();
            if (energyDensity > 0) HeatUp(energyDensity, capacity);
            else CoolDown(-(double)energyDensity, capacity);
            _temperature = Math.Max(_temperature, 1.0E-4F);
        }

        private void HeatUp(double energy, double capacity)
        {
            var step = 0.0;
            for (var i = 0;; i++)
            {
                var target = (float)(_temperature + energy / capacity);
                var boilingPoint = CanBoilAt(target) ? GetBoilingPoint() : float.MaxValue;
                var (gasPoint, gas) = _nextHigherBoilingPoint;
                if (target < boilingPoint && (gas == null || target < gasPoint))
                {
                    _temperature = target;
                    return;
                }

                if (gas != null && gasPoint <= boilingPoint)
                {
                    energy = FreeGas(gas, gasPoint, energy, capacity);
                }
                else
                {
                    if (step == 0) step = GetBoilingStep();
                    energy = Boil(energy, capacity, boilingPoint, i < MostBoilingSteps ? step : double.MaxValue);
                }

                UpdateNextBoilingPoints();
                if (energy <= 0) return;
                if (i <= 2 * MostBoilingSteps) continue;

                //Note: only a rounding error can still be a liquid here, and it must not take all the heat
                _temperature = (float)(_temperature + energy / capacity);
                return;
            }
        }

        // A liquefied gas, which boils at its own temperature
        private double FreeGas(Molecule gas, float gasPoint, double energy, double capacity)
        {
            energy -= (gasPoint - _temperature) * capacity;
            _temperature = gasPoint;
            var moles = GetMoles(gas);
            var needed = (double)moles * (1.0F - _states[gas]) * gas.GetLatentHeat();
            _equilibrium = false;
            _boiling = energy <= needed;
            if (!_boiling)
            {
                _states[gas] = 1;
                return energy - needed;
            }

            _states[gas] += (float)(energy / (gas.GetLatentHeat() * moles));
            return 0;
        }

        /// <param name="energy"> That it gives away, positive </param>
        private void CoolDown(double energy, double capacity)
        {
            for (var i = 0;; i++)
            {
                var target = (float)(_temperature - energy / capacity);
                var steam = FindSteam(out var hasLiquid, out var isAlone, out var moles);
                var hasSteam = steam != null || hasLiquid && HasEscapedAcids();
                var steamPoint = !hasSteam ? 0 : Math.Min(_temperature, GetCondensationPoint(steam, hasLiquid));
                var (gasPoint, gas) = _nextLowerBoilingPoint;
                if ((!hasSteam || target >= steamPoint) && (gas == null || target >= gasPoint))
                {
                    _temperature = target;
                    return;
                }

                if (!hasSteam || gas != null && gasPoint > steamPoint)
                {
                    energy = LiquefyGas(gas, gasPoint, energy, capacity);
                }
                else
                {
                    energy -= (_temperature - steamPoint) * capacity;
                    _temperature = steamPoint;
                    var most = isAlone || i > MostBoilingSteps ? double.MaxValue : moles * BoilingStep;
                    energy -= hasLiquid ? ReturnSteam(energy, most) : CondenseSteam(steam, energy, most);
                }

                UpdateNextBoilingPoints();
                if (energy <= 0) return;
            }
        }

        private double LiquefyGas(Molecule gas, float gasPoint, double energy, double capacity)
        {
            energy -= (_temperature - gasPoint) * capacity;
            _temperature = gasPoint;
            var moles = GetMoles(gas);
            var given = (double)moles * _states[gas] * gas.GetLatentHeat();
            _equilibrium = false;
            _boiling = energy <= given;
            if (!_boiling)
            {
                _states[gas] = 0;
                return energy - given;
            }

            _states[gas] -= (float)(energy / (gas.GetLatentHeat() * moles));
            return 0;
        }

        /// <summary>
        /// The part of the heat that a source of the given temperature can give in one step,
        /// so that it never makes the Mixture hotter than itself.
        /// </summary>
        public float LimitHeating(float heat, float volume, float maxTemperature)
        {
            if (_temperature >= maxTemperature) return 0.0F;

            var heatToReachMaximum = (maxTemperature - _temperature) * GetVolumetricHeatCapacity() * volume;
            return Math.Min(heat, heatToReachMaximum);
        }

        public float GetVolumetricHeatCapacity()
        {
            var totalHeatCapacity = 0.0F;

            foreach (var entry in _mixtureComposition)
            {
                totalHeatCapacity += entry.Key.GetMolarHeatCapacity() * entry.Value;
            }

            foreach (var entry in _solidMolecules)
            {
                totalHeatCapacity += entry.Key.GetMolarHeatCapacity() * entry.Value;
            }

            return totalHeatCapacity;
        }

        private void UpdateNextBoilingPoints()
        {
            _nextHigherBoilingPoint = (float.MaxValue, null);
            _nextLowerBoilingPoint = (0f, null);
            _lowestBoilingPoint = float.MaxValue;
            foreach (var molecule in _mixtureComposition.Keys)
            {
                var bp = GetBoilingPoint(molecule);
                if (molecule.BoilsWithOthers)
                {
                    _lowestBoilingPoint = Math.Min(_lowestBoilingPoint, bp);
                    continue;
                }

                //Note: at its boiling point, a Molecule can condense only if it has gas and boil only if it has liquid
                var isAtBoilingPoint = Math.Abs(bp - _temperature) < 0.001;
                var gasPart = _states.GetValueOrDefault(molecule);
                if (isAtBoilingPoint ? gasPart > 0.0F : bp < _temperature)
                {
                    if (bp > _nextLowerBoilingPoint.Item1) _nextLowerBoilingPoint = (bp, molecule);
                }

                if (isAtBoilingPoint ? gasPart < 1.0F : bp > _temperature)
                {
                    // If the boiling point is higher than the current temperature.
                    if (bp < _nextHigherBoilingPoint.Item1) _nextHigherBoilingPoint = (bp, molecule);
                }
            }
        }
    }
}
