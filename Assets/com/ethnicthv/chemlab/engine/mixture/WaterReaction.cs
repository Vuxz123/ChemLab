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

        /// <summary> Whether even the last bit has to wait. Otherwise it reacts at once </summary>
        public readonly bool KeepsTraces;

        // In cm² for a liter. A solid that is not there yet starts to grow on the glass
        private const double GlassSurface = 100;

        // Moles for a second at 25 degrees with a mole of everything, for a liter or for a cm² of the solid
        private readonly double _rate;
        private readonly bool _isOnSurface;

        // In kJ for a mole
        private readonly double _activationEnergy;
        private readonly (Molecule Molecule, double Order)[] _orders;
        private readonly (Molecule Molecule, double Order)[] _ordersBack;
        private readonly Func<Mixture, double> _getSlowing;

        /// <param name="getOrder"> The order of a fluid, null if it is 1 for all of them </param>
        /// <param name="isOnSurface">
        /// Whether the rate is the one of a cm² of the solid. Otherwise it is the one of a liter, with any solid
        /// </param>
        /// <param name="getSlowing"> How many times slower other Molecules make the reaction, null if they do not </param>
        /// <param name="keepsTraces">
        /// For something that breaks down slowly, or another reaction that makes it little by little would lose all of it
        /// </param>
        public WaterReaction(Equilibrium equilibrium, double rate, double activationEnergy,
            Func<Molecule, double> getOrder = null, Func<Mixture, double> getSlowing = null, bool isOnSurface = false, bool keepsTraces = false)
        {
            Equilibrium = equilibrium;
            HasSpeed = true;
            KeepsTraces = keepsTraces;
            _rate = rate;
            _activationEnergy = activationEnergy;
            _isOnSurface = isOnSurface;
            _orders = FindOrders(equilibrium.Reactants);
            _ordersBack = FindOrders(equilibrium.Products);
            _getSlowing = getSlowing;

            (Molecule, double)[] FindOrders((Molecule Molecule, int)[] side)
            {
                return side.Where(entry => entry.Molecule != Molecules.Water && !(isOnSurface && entry.Molecule.IsSolid())).Select(entry =>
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

            if (_isOnSurface) speed *= GetSurface(mixture, goesBack);
            return _getSlowing == null ? speed : speed / _getSlowing(mixture);
        }

        private double GetSurface(Mixture mixture, bool goesBack)
        {
            var surface = FindSurface(goesBack ? Equilibrium.Products : Equilibrium.Reactants);
            return surface ?? Math.Max(GlassSurface, FindSurface(goesBack ? Equilibrium.Reactants : Equilibrium.Products) ?? 0);

            //Note: two solids can only touch where the smaller surface is
            double? FindSurface((Molecule Molecule, int)[] side)
            {
                double? smallest = null;
                foreach (var (molecule, _) in side)
                {
                    if (molecule.IsSolid()) smallest = Math.Min(smallest ?? double.MaxValue, mixture.GetSurface(molecule));
                }

                return smallest;
            }
        }
    }
}
