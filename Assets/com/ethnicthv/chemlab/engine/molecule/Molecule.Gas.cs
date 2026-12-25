using System;
using com.ethnicthv.chemlab.engine.reaction;

namespace com.ethnicthv.chemlab.engine.molecule
{
    public partial class Molecule
    {
        // The rule of Trouton, in J for a mole and a kelvin: how much heat it takes to boil most liquids. Ones with hydrogen bonds
        // take up to a quarter more
        private const double TroutonConstant = 88;

        private const float NeverBoils = 1E10F;

        // In J for a mole and a kelvin
        private const double GasConstant = ReactionEnergy.GasConstant * 1000;

        // Of what never boils, so it makes no difference
        private const float NoLatentHeat = 20000;

        // At 25 degrees
        private double _gasSolubility;

        // In J for a mole and a kelvin: how much more heat it takes to become vapor for each kelvin below the boiling point. 0 if it is
        // not known
        private double _vaporHeatGrowth;

        // Each step doubles the number of digits
        private const int BoilingPointSteps = 3;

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
            var steam = Molecules.Water.GetVaporPressure(temperature);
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

        /// <returns> Of the liquid alone in atmospheres. Besides water, up to a fifth too high far below the boiling point </returns>
        public double GetVaporPressure(double temperature)
        {
            if (_boilingPoint is <= 0 or >= NeverBoils) return 0;
            double boilingPoint = _boilingPoint;
            var heat = Math.Max(_latentHeat, EstimateLatentHeat());
            var way = 1 / boilingPoint - 1 / temperature;
            if (_vaporHeatGrowth == 0 || temperature >= boilingPoint) return Math.Exp(heat / GasConstant * way);
            return Math.Exp(((heat + _vaporHeatGrowth * boilingPoint) * way - _vaporHeatGrowth * Math.Log(temperature / boilingPoint)) / GasConstant);
        }

        /// <summary> How fast the logarithm of the vapor pressure falls with one divided by the temperature </summary>
        internal double GetVaporSlope(double temperature)
        {
            var growth = temperature < _boilingPoint ? _vaporHeatGrowth * (_boilingPoint - temperature) : 0;
            return (Math.Max(_latentHeat, EstimateLatentHeat()) + growth) / GasConstant;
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
            var kelvins = 1 / (1.0 / _boilingPoint - GasConstant / heat * Math.Log(pressure));
            if (_vaporHeatGrowth == 0 || heatPart != 1 || pressure > 1 || kelvins <= 0) return (float)kelvins;

            for (var i = 0; i < BoilingPointSteps; i++) kelvins = 1 / (1 / kelvins + Math.Log(GetVaporPressure(kelvins) / pressure) / GetVaporSlope(kelvins));
            return (float)kelvins;
        }
    }
}
