using System;
using System.Linq;
using com.ethnicthv.chemlab.engine.molecule;
using com.ethnicthv.chemlab.engine.reaction;

namespace com.ethnicthv.chemlab.engine.mixture
{
    /// <summary>
    /// A generated reaction in water: where it stops comes from the energy of the substances, and how fast it gets there
    /// is given for each kind of reaction. It never changes once created.
    /// </summary>
    public sealed class WaterReaction
    {
        //Note: only the surface of a solid reacts
        private const double SolidOrder = 2 / 3.0;

        public readonly Equilibrium Equilibrium;

        /// <summary> Whether it has a speed. Without one, it is as fast as salts dissolve </summary>
        public readonly bool HasSpeed;

        // Moles for a liter and a second at 25 degrees, with a mole of everything
        private readonly double _rate;

        // In kJ for a mole
        private readonly double _activationEnergy;
        private readonly (Molecule Molecule, double Order)[] _orders;
        private readonly (Molecule Molecule, double Order)[] _ordersBack;
        private readonly Func<Mixture, double> _getSlowing;

        /// <param name="getOrder"> The order of a fluid, null if it is 1 for all of them </param>
        /// <param name="getSlowing"> How many times slower other Molecules make the reaction, null if they do not </param>
        public WaterReaction(Equilibrium equilibrium, double rate, double activationEnergy,
            Func<Molecule, double> getOrder = null, Func<Mixture, double> getSlowing = null)
        {
            Equilibrium = equilibrium;
            HasSpeed = true;
            _rate = rate;
            _activationEnergy = activationEnergy;
            _orders = FindOrders(equilibrium.Reactants);
            _ordersBack = FindOrders(equilibrium.Products);
            _getSlowing = getSlowing;

            (Molecule, double)[] FindOrders((Molecule Molecule, int)[] side)
            {
                return side.Where(entry => entry.Molecule != Molecules.Water).Select(entry =>
                    (entry.Molecule, entry.Molecule.IsSolid() ? SolidOrder : getOrder?.Invoke(entry.Molecule) ?? 1)).ToArray();
            }
        }

        /// <summary>
        /// A reaction without a speed of its own.
        /// </summary>
        public WaterReaction(Equilibrium equilibrium)
        {
            Equilibrium = equilibrium;
        }

        /// <summary>
        /// How many moles of the reaction a liter of the Mixture does in a second.
        /// </summary>
        public double GetSpeed(Mixture mixture, bool goesBack)
        {
            var speed = _rate * Math.Exp(_activationEnergy / ReactionEnergy.GasConstant *
                                         (1 / ReactionEnergy.StandardTemperature - 1 / mixture.GetTemperature()));
            foreach (var (molecule, order) in goesBack ? _ordersBack : _orders)
            {
                if (molecule.IsSolubleGas || !Equilibrium.IsGas(molecule, mixture))
                    speed *= Math.Pow(mixture.GetMoles(molecule), order);
            }

            return _getSlowing == null ? speed : speed / _getSlowing(mixture);
        }
    }
}
