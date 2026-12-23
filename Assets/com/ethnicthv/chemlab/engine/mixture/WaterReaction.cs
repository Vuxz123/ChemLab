using System;
using System.Linq;
using com.ethnicthv.chemlab.engine.molecule;
using com.ethnicthv.chemlab.engine.reaction;

namespace com.ethnicthv.chemlab.engine.mixture
{
    /// <summary>
    /// A generated reaction in water: where it stops comes from the energy of the substances, and how fast it gets there
    /// is chosen for each kind of reaction. It never changes once created.
    /// </summary>
    internal sealed class WaterReaction
    {
        //Note: only the surface of a solid reacts
        private const double SolidOrder = 2 / 3.0;

        // How much a mole of the inhibitor in a liter slows the reaction down
        private const double InhibitorStrength = 50;

        public readonly Equilibrium Equilibrium;

        /// <summary> In kJ for a mole of the reaction, negative if it gives heat </summary>
        public readonly double Enthalpy;

        // Moles for a liter and a second at 25 degrees, with a mole of everything
        private readonly double _rate;

        // In kJ for a mole
        private readonly double _activationEnergy;
        private readonly (Molecule Molecule, double Order)[] _orders;
        private readonly (Molecule Molecule, double Order)[] _ordersBack;
        private readonly Molecule _inhibitor;

        /// <param name="getOrder"> The order of a fluid, null if it is 1 for all of them </param>
        /// <param name="inhibitor"> A Molecule that slows the reaction down, null if there is none </param>
        public WaterReaction(Equilibrium equilibrium, double enthalpy, double rate, double activationEnergy,
            Func<Molecule, double> getOrder = null, Molecule inhibitor = null)
        {
            Equilibrium = equilibrium;
            Enthalpy = enthalpy;
            _rate = rate;
            _activationEnergy = activationEnergy;
            _orders = FindOrders(equilibrium.Reactants);
            _ordersBack = FindOrders(equilibrium.Products);
            _inhibitor = inhibitor;

            (Molecule, double)[] FindOrders((Molecule Molecule, int)[] side)
            {
                return side.Where(entry => entry.Molecule != Molecules.Water).Select(entry =>
                    (entry.Molecule, entry.Molecule.IsSolid() ? SolidOrder : getOrder?.Invoke(entry.Molecule) ?? 1)).ToArray();
            }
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
                if (!Equilibrium.IsGas(molecule, mixture)) speed *= Math.Pow(mixture.GetMoles(molecule), order);
            }

            return _inhibitor == null ? speed : speed / (1 + InhibitorStrength * mixture.GetMoles(_inhibitor));
        }
    }
}
