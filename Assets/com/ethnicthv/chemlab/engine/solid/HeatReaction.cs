using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.molecule;
using com.ethnicthv.chemlab.engine.reaction;

namespace com.ethnicthv.chemlab.engine.solid
{
    /// <summary>
    /// What a dry solid does when it gets hot: it breaks up, or it burns in the air. It never changes once created.
    /// </summary>
    public sealed class HeatReaction
    {
        // The part of a solid that breaks up in a second, once its gas can push the air away
        private const double FastestPart = 0.3;

        // Less pressure than that, in atmospheres, would take hours
        private const double SmallestPressure = 0.001;

        public readonly Molecule Solid;

        /// <summary> For a mole of the solid. Gases and other solids, without the oxygen that it takes from the air </summary>
        public readonly IReadOnlyList<(Molecule Molecule, double Count)> Products;

        /// <summary> In kJ for a mole of the solid, negative if it gives heat </summary>
        public readonly double Enthalpy;

        /// <summary> In kelvins, it is too slow below it </summary>
        public readonly double LowestTemperature;

        /// <summary> null if it breaks up without the air </summary>
        public readonly Combustion Combustion;

        private readonly double _gibbs;
        private readonly double _gasCount;

        internal HeatReaction(Molecule solid, IReadOnlyList<(Molecule, double)> products, double enthalpy, double gibbs,
            double lowestTemperature, Combustion combustion = null)
        {
            Solid = solid;
            Products = products;
            Enthalpy = enthalpy;
            LowestTemperature = lowestTemperature;
            Combustion = combustion;
            _gibbs = gibbs;
            _gasCount = Products.Where(product => !product.Molecule.IsSolid()).Sum(product => product.Count);
        }

        /// <param name="temperature"> In kelvins </param>
        /// <param name="moles"> How much of the solid there is </param>
        /// <returns> How many moles react in a second </returns>
        public double GetSpeed(double temperature, double moles)
        {
            if (temperature < LowestTemperature) return 0;
            if (Combustion != null) return Combustion.GetSpeed(Solid, moles);
            var pressure = GetPressure(temperature);
            return pressure < SmallestPressure ? 0 : FastestPart * Math.Min(1, pressure) * moles;
        }

        /// <summary>
        /// The pressure of the gases that the solid gives, in atmospheres. At one, it breaks up quickly.
        /// </summary>
        public double GetPressure(double temperature)
        {
            var entropy = (Enthalpy - _gibbs) / ReactionEnergy.StandardTemperature;
            return Math.Exp((entropy * temperature - Enthalpy) / (ReactionEnergy.GasConstant * temperature * _gasCount));
        }
    }
}
