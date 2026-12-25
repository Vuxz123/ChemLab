using System;
using com.ethnicthv.chemlab.engine.molecule;

namespace com.ethnicthv.chemlab.engine.mixture
{
    // What the gas above the liquid does to it: everything boils later, and the water holds more gas
    public partial class Mixture
    {
        private const float LowestPressure = 0.01F;

        // No vessel of a laboratory holds more, and gases would behave in another way
        private const float HighestPressure = 50;

        // In kelvins, as a boiling liquid is right at its boiling point
        private const float BoilingPrecision = 0.01F;

        private float _pressure = 1;

        /// <summary>
        /// The one of all the gas above the liquid in atmospheres, 1 if the vessel is open. Whoever has the vessel sets it before a
        /// tick, as this does not know how much room there is for the gas. A copy keeps it, what is mixed is open again.
        /// </summary>
        /// <remarks>
        /// With less pressure, a liquid that is too hot now boils at once and gets colder. With more, the steam that is still in here
        /// becomes a liquid again. Neither makes or takes any heat.
        /// </remarks>
        public float Pressure
        {
            get => _pressure;
            set
            {
                var pressure = float.IsNaN(value) ? 1 : Math.Clamp(value, LowestPressure, HighestPressure);
                if (pressure == _pressure) return;

                var old = _pressure;
                _pressure = pressure;
                ChangeBoiling(old);
                UpdateNextBoilingPoints();
                SettleBoiling();
                UpdateNextBoilingPoints();
                _equilibrium = false;
            }
        }

        /// <returns> In kelvins, with the pressure of this Mixture </returns>
        public float GetBoilingPoint(Molecule molecule)
        {
            return molecule.GetBoilingPoint(_pressure);
        }

        private void ChangeBoiling(float oldPressure)
        {
            var isLower = _pressure < oldPressure;
            var start = isLower ? float.MaxValue : 0;
            foreach (var (molecule, moles) in _mixtureComposition)
            {
                if (moles <= 0 || molecule.BoilsWithOthers) continue;
                var (before, now) = (molecule.GetBoilingPoint(oldPressure), GetBoilingPoint(molecule));
                var gasPart = _states[molecule];
                //Note: a gas that is dissolved was already above its boiling point, so it does not boil here
                if (isLower && gasPart < 1 && before > _temperature - BoilingPrecision && now < _temperature) start = Math.Min(start, now);
                if (!isLower && gasPart > 0 && before < _temperature + BoilingPrecision && now > _temperature) start = Math.Max(start, now);
            }

            if (start == 0 || start == float.MaxValue) return;

            //Note: from there, the heat that is too much or missing boils or condenses one Molecule after the other
            var heat = (_temperature - start) * GetVolumetricHeatCapacity();
            _temperature = start;
            UpdateNextBoilingPoints();
            Heat(heat);
        }
    }
}
