using System;
using com.ethnicthv.chemlab.engine.reaction;

namespace com.ethnicthv.chemlab.engine.solid
{
    /// <summary>
    /// For solids that do not wait for a temperature, but get faster and faster with it.
    /// </summary>
    internal sealed class SlowStart
    {
        // Of the solid, for a second
        private readonly double _part;
        private readonly double _temperature;
        private readonly double _activationEnergy;

        /// <param name="part"> Of the solid that reacts in a second at the temperature </param>
        /// <param name="temperature"> In kelvins </param>
        /// <param name="activationEnergy"> In kJ/mol </param>
        public SlowStart(double part, double temperature, double activationEnergy)
        {
            _part = part;
            _temperature = temperature;
            _activationEnergy = activationEnergy;
        }

        public double GetPart(double temperature)
        {
            return _part * Math.Exp(_activationEnergy / ReactionEnergy.GasConstant * (1 / _temperature - 1 / temperature));
        }
    }
}
