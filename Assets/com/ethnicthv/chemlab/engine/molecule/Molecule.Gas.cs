using System;
using com.ethnicthv.chemlab.engine.reaction;

namespace com.ethnicthv.chemlab.engine.molecule
{
    public partial class Molecule
    {
        private const double WaterBoilingPoint = 373.15;

        // In kJ for a mole, as the latent heat of water
        private const double WaterEvaporation = 40.65;

        // The rule of Trouton, in J for a mole and a kelvin: how much heat it takes to boil most liquids. Ones with hydrogen bonds
        // take up to a quarter more
        private const double TroutonConstant = 88;

        private const float NeverBoils = 1E10F;

        // Of what never boils, so it makes no difference
        private const float NoLatentHeat = 20000;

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
        /// <param name="pressure"> Of the gas and the steam together, in atmospheres </param>
        public double GetGasSolubility(double temperature, double pressure = 1)
        {
            //Note: hot water makes steam that takes the place of the gas, so nothing is left in boiling water
            var steam = Math.Exp(WaterEvaporation / ReactionEnergy.GasConstant * (1 / WaterBoilingPoint - 1 / temperature));
            if (steam >= pressure) return 0;

            return (pressure - steam) * _gasSolubility * Math.Exp(GasDissolutionEnthalpy / ReactionEnergy.GasConstant *
                (1 / ReactionEnergy.StandardTemperature - 1 / temperature));
        }

        /// <returns> In J for a mole </returns>
        private float EstimateLatentHeat()
        {
            return _boilingPoint is > 0 and < NeverBoils ? (float)TroutonConstant * _boilingPoint : NoLatentHeat;
        }

        /// <summary>
        /// Whether it is a liquid at room temperature. In a mixture these boil together, and not one after the other.
        /// </summary>
        public bool BoilsWithOthers => _boilingPoint > ReactionEnergy.StandardTemperature && _boilingPoint < NeverBoils && _gasSolubility <= 0
                                       && _charge == 0 && !IsSolid();

        /// <returns> Of the liquid alone in atmospheres, up to a fifth too high far below the boiling point </returns>
        public double GetVaporPressure(double temperature)
        {
            if (_boilingPoint is <= 0 or >= NeverBoils) return 0;
            return Math.Exp(Math.Max(_latentHeat, EstimateLatentHeat()) / (ReactionEnergy.GasConstant * 1000) * (1 / (double)_boilingPoint - 1 / temperature));
        }

        /// <summary> How fast the logarithm of the vapor pressure falls with one divided by the temperature </summary>
        internal double GetVaporSlope()
        {
            return Math.Max(_latentHeat, EstimateLatentHeat()) / (ReactionEnergy.GasConstant * 1000);
        }

        /// <summary>
        /// Calculated with the equation of Clausius and Clapeyron: water boils at 121 degrees with two atmospheres.
        /// </summary>
        /// <param name="pressure"> In atmospheres </param>
        /// <param name="heatPart"> How much more heat it takes to boil, as it is colder than the boiling point </param>
        /// <returns> In kelvins </returns>
        public float GetBoilingPoint(float pressure, double heatPart = 1)
        {
            //Note: salts and ions never boil
            if (pressure == 1 && heatPart == 1 || _boilingPoint <= 0 || _boilingPoint >= NeverBoils) return _boilingPoint;

            //Note: steam that stays together in pairs takes less heat, but the boiling point changes as for the others
            var heat = Math.Max(_latentHeat, EstimateLatentHeat()) * heatPart;
            return (float)(1 / (1.0 / _boilingPoint - ReactionEnergy.GasConstant * 1000 / heat * Math.Log(pressure)));
        }
    }
}
