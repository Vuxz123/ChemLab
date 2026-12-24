using System;
using System.Collections.Generic;
using com.ethnicthv.chemlab.engine.molecule;

namespace com.ethnicthv.chemlab.engine.reaction
{
    /// <summary>
    /// The energy that a reaction takes, in kJ. It tells the heat and where the equilibrium is, but not how fast it goes.
    /// </summary>
    public readonly struct ReactionEnergy
    {
        // In kJ/(mol.K)
        public const double GasConstant = 8.314462E-3;

        // Of the published energies
        public const double StandardTemperature = 298.15;

        public readonly double Enthalpy;
        public readonly double Gibbs;

        private ReactionEnergy(double enthalpy, double gibbs)
        {
            Enthalpy = enthalpy;
            Gibbs = gibbs;
        }

        // Of liquid water, in kelvins
        private const double MinWaterTemperature = 250;
        private const double MaxWaterTemperature = 400;

        /// <summary>
        /// What an equilibrium constant in water becomes at another temperature.
        /// </summary>
        /// <param name="constant"> At 25 degrees </param>
        /// <param name="enthalpy"> In kJ for a mole of the reaction </param>
        /// <param name="temperature"> in kelvins </param>
        public static double ChangeConstant(double constant, double enthalpy, double temperature)
        {
            temperature = Math.Clamp(temperature, MinWaterTemperature, MaxWaterTemperature);
            return constant * Math.Exp(enthalpy / GasConstant * (1 / StandardTemperature - 1 / temperature));
        }

        /// <returns> null if the energy of one of the substances is not known </returns>
        public static ReactionEnergy? Find(IEnumerable<(Molecule Molecule, int Count)> reactants,
            IEnumerable<(Molecule Molecule, int Count)> products)
        {
            var (enthalpy, gibbs) = (0.0, 0.0);
            return Add(reactants, -1) && Add(products, 1) ? new ReactionEnergy(enthalpy, gibbs) : null;

            bool Add(IEnumerable<(Molecule Molecule, int Count)> side, int sign)
            {
                foreach (var (molecule, count) in side)
                {
                    if (molecule.GetFormationEnergy() is not { } energy) return false;
                    enthalpy += sign * count * energy.Enthalpy;
                    gibbs += sign * count * energy.Gibbs;
                }

                return true;
            }
        }

        /// <summary>
        /// The product of the concentrations of the products, divided by the one of the reactants, once nothing changes
        /// anymore. Solids and water do not count.
        /// </summary>
        public double GetEquilibriumConstant(double temperature)
        {
            var entropy = (Enthalpy - Gibbs) / StandardTemperature;
            return Math.Exp((entropy * temperature - Enthalpy) / (GasConstant * temperature));
        }
    }
}
