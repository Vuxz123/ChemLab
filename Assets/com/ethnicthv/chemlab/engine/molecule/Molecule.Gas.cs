using System;
using com.ethnicthv.chemlab.engine.reaction;

namespace com.ethnicthv.chemlab.engine.molecule
{
    public partial class Molecule
    {
        private const double WaterBoilingPoint = 373.15;

        // In kJ for a mole
        private const double WaterEvaporation = 40.7;

        // At 25 degrees
        private double _gasSolubility;

        /// <summary>
        /// The heat that a mole of this gas takes when it dissolves in water, in kJ. It is negative, as it gives heat.
        /// 0 if it does not dissolve.
        /// </summary>
        public double GasDissolutionEnthalpy { get; private set; }

        /// <summary>
        /// Whether water holds some of this gas as it is. The part that becomes ions is not counted.
        /// </summary>
        public bool IsSolubleGas => _gasSolubility > 0;

        /// <summary>
        /// How much of this gas a liter of water holds when there is nothing but the gas and steam above it, in moles.
        /// </summary>
        /// <param name="temperature"> in kelvins </param>
        public double GetGasSolubility(double temperature)
        {
            //Note: hot water makes steam that takes the place of the gas, so nothing is left in boiling water
            var steam = Math.Exp(WaterEvaporation / ReactionEnergy.GasConstant * (1 / WaterBoilingPoint - 1 / temperature));
            if (steam >= 1) return 0;

            return (1 - steam) * _gasSolubility * Math.Exp(GasDissolutionEnthalpy / ReactionEnergy.GasConstant *
                (1 / ReactionEnergy.StandardTemperature - 1 / temperature));
        }
    }
}
