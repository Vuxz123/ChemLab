using System;
using System.Collections.Generic;
using com.ethnicthv.chemlab.engine.molecule;

namespace com.ethnicthv.chemlab.engine.mixture
{
    public partial class Mixture
    {
        public void Heat(float energyDensity)
        {
            var volumetricHeatCapacity = GetVolumetricHeatCapacity();

            if (volumetricHeatCapacity == 0.0F) return;

            var temperatureChange = energyDensity / volumetricHeatCapacity;

            if (temperatureChange == 0.0F) return;
            Molecule molecule;
            float liquidConcentration;
            float energyRequiredToFullyBoil;
            float boiled;
            if (temperatureChange > 0.0F) // If the temperature would be increasing
            {
                if (_nextHigherBoilingPoint.Item2 != null
                    && _temperature + temperatureChange >= _nextHigherBoilingPoint.Item1)
                {
                    // If a Molecule needs to boil before the temperature can change
                    temperatureChange =
                        _nextHigherBoilingPoint.Item1 -
                        _temperature; // Only increase the temperature by enough to get to the next BP
                    _temperature += temperatureChange; // Raise the Mixture to the boiling point
                    energyDensity -=
                        temperatureChange *
                        volumetricHeatCapacity; // Energy leftover once the Mixture has been raised to the boiling point
                    molecule = _nextHigherBoilingPoint.Item2;
                    liquidConcentration =
                        GetMoles(molecule) * (1.0F - _states[molecule]); // The moles per bucket of liquid Molecules
                    energyRequiredToFullyBoil =
                        liquidConcentration *
                        molecule.GetLatentHeat(); // The energy density required to boil all remaining liquid

                    if (energyDensity > energyRequiredToFullyBoil)
                    {
                        // If there is leftover energy once the Molecule has been boiled
                        _states[molecule] = 1; // Convert the Molecule fully to gas
                        UpdateNextBoilingPoints();
                        _boiling =
                            false; // If we're just increasing the temperature, then all Molecule are either fully gaseous or liquid
                        Heat(energyDensity - energyRequiredToFullyBoil); // Continue heating
                    }
                    else
                    {
                        // If there is no leftover energy and the Molecule is still boiling
                        boiled = energyDensity /
                                 (molecule.GetLatentHeat() *
                                  GetMoles(
                                      molecule)); // The proportion of all of the Molecule which is additionally boiled

                        if (_states.ContainsKey(molecule))
                        {
                            _states[molecule] += boiled;
                        }
                        else
                        {
                            _states[molecule] = boiled;
                        }

                        UpdateNextBoilingPoints();
                        _boiling =
                            true; // Set the fact that there is a Molecule which will be not fully gaseous or liquid
                    }

                    _equilibrium = false; // Equilibrium is broken when a Molecule boils
                }
                else
                {
                    _temperature += temperatureChange;
                }
            } // If the temperature would be decreasing
            else if (_nextLowerBoilingPoint.Item2 != null &&
                     _temperature + temperatureChange < _nextLowerBoilingPoint.Item1)
            {
                // If a Molecule needs to condense before the temperature can change
                temperatureChange =
                    _nextLowerBoilingPoint.Item1 -
                    _temperature; // Only decrease the temperature by enough to get to the next condensation point
                _temperature += temperatureChange; // Decrease the Mixture to the boiling point
                energyDensity -=
                    temperatureChange *
                    volumetricHeatCapacity; // Additional energy once the Mixture has been lowered to the condensation point

                molecule = _nextLowerBoilingPoint.Item2;
                liquidConcentration = GetMoles(molecule) * _states[molecule];
                energyRequiredToFullyBoil =
                    liquidConcentration *
                    molecule.GetLatentHeat(); // The energy density which could be released when all remaining gas is condensed
                if (energyDensity < -energyRequiredToFullyBoil)
                {
                    // If there is more energy that needs to be released than the condensation can supply
                    _states[molecule] = 0; // Convert the Molecule fully to liquid
                    UpdateNextBoilingPoints();
                    _boiling = false; // If we're just increasing the temperature, then all Molecule are either fully gaseous or liquid
                    Heat(energyDensity + energyRequiredToFullyBoil); // Continue cooling
                }
                else
                {
                    boiled = -energyDensity / (molecule.GetLatentHeat() * GetMoles(molecule));
                    if (_states.ContainsKey(molecule))
                    {
                        _states[molecule] = _states[molecule] + 1.0F - boiled - 1.0F;
                    }
                    else
                    {
                        _states[molecule] = 1.0F - boiled;
                    }

                    UpdateNextBoilingPoints();
                    _boiling = true; // Set the fact that a Molecule is currently not fully gaseous or liquid
                }

                _equilibrium = false; // Equilibrium is broken when a Molecule condenses
            }
            else
            {
                _temperature += temperatureChange;
            }

            _temperature = Math.Max(_temperature, 1.0E-4F);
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
            foreach (var molecule in _mixtureComposition.Keys)
            {
                var bp = molecule.GetBoilingPoint();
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
