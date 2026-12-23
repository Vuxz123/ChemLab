using System;
using com.ethnicthv.chemlab.engine.molecule;

namespace com.ethnicthv.chemlab.engine.mixture
{
    /// <summary>
    /// A reaction in water that can go both ways, until the concentrations reach the equilibrium constant. The Molecules
    /// are the ones that a Mixture has. It never changes once created.
    /// </summary>
    internal sealed class Equilibrium
    {
        private const int BisectionSteps = 60;

        // [H+][OH-] in water
        private const double WaterProduct = 1E-14;

        public readonly (Molecule Molecule, int Count)[] Reactants;
        public readonly (Molecule Molecule, int Count)[] Products;

        /// <summary> In kJ for a mole of the reaction, negative if it gives heat </summary>
        public readonly double Enthalpy;

        private readonly Func<double, double> _getConstant;

        /// <param name="getConstant"> The equilibrium constant at a temperature in kelvins </param>
        /// <param name="enthalpy"> See <see cref="Enthalpy"/> </param>
        public Equilibrium((Molecule, int)[] reactants, (Molecule, int)[] products, Func<double, double> getConstant,
            double enthalpy)
        {
            Reactants = reactants;
            Products = products;
            _getConstant = getConstant;
            Enthalpy = enthalpy;
        }

        /// <summary>
        /// How many moles the reaction could do with all of the reactants.
        /// </summary>
        public double GetPossibleMoles(Mixture mixture)
        {
            return GetPossibleMoles(mixture, Reactants);
        }

        /// <summary>
        /// How many moles the reaction could go back with all of the products.
        /// </summary>
        public double GetPossibleMolesBack(Mixture mixture)
        {
            return GetPossibleMoles(mixture, Products);
        }

        private static double GetPossibleMoles(Mixture mixture, (Molecule Molecule, int Count)[] side)
        {
            var possible = double.MaxValue;
            foreach (var (molecule, count) in side)
            {
                possible = Math.Min(possible, mixture.GetMoles(molecule) / (double)count);
            }

            return possible;
        }

        /// <summary>
        /// How many moles the reaction has to do to reach the equilibrium, negative if it has to go back.
        /// </summary>
        /// <param name="waterVolume"> in liters for a liter of the Mixture, more than 0 </param>
        public double FindMoles(Mixture mixture, double waterVolume)
        {
            var constant = _getConstant(mixture.GetTemperature());
            var isTooFar = IsTooFar(mixture, waterVolume, 0, constant);
            var possible = isTooFar ? 0 : GetPossibleMoles(mixture);
            if (!isTooFar && (possible <= 0 || !IsTooFar(mixture, waterVolume, possible, constant))) return possible;

            var low = isTooFar ? -GetPossibleMolesBack(mixture) : 0;
            var high = possible;
            for (var i = 0; i < BisectionSteps; i++)
            {
                var middle = (low + high) / 2;
                if (IsTooFar(mixture, waterVolume, middle, constant)) high = middle;
                else low = middle;
            }

            return (low + high) / 2;
        }

        /// <summary>
        /// Whether there is too much of the products.
        /// </summary>
        public bool IsTooFar(Mixture mixture, double waterVolume)
        {
            return IsTooFar(mixture, waterVolume, 0, _getConstant(mixture.GetTemperature()));
        }

        //Note: after some more moles of the reaction
        private bool IsTooFar(Mixture mixture, double waterVolume, double moles, double constant)
        {
            return GetProduct(mixture, waterVolume, Products, moles) >
                   constant * GetProduct(mixture, waterVolume, Reactants, -moles);
        }

        private static double GetProduct(Mixture mixture, double waterVolume, (Molecule Molecule, int Count)[] side,
            double moles)
        {
            var product = 1.0;
            foreach (var (molecule, count) in side)
            {
                //Note: there is always enough of them, or they leave as bubbles, so their amount makes no difference
                if (molecule.IsSolid() || molecule == Molecules.Water || IsGas(molecule, mixture)) continue;

                var concentration = GetConcentration(mixture, molecule, waterVolume, count * moles);
                for (var n = 0; n < count; n++) product *= concentration;
            }

            return product;
        }

        public static bool IsGas(Molecule molecule, Mixture mixture)
        {
            return molecule.GetBoilingPoint() < mixture.GetTemperature();
        }

        private static double GetConcentration(Mixture mixture, Molecule molecule, double waterVolume, double added)
        {
            var concentration = (mixture.GetMoles(molecule) + added) / waterVolume;
            if (molecule != Molecules.Hydroxide) return Math.Max(0, concentration);

            //Note: an acid takes the hydroxide away, so a hydroxide dissolves in it
            var free = concentration - mixture.GetMoles(Molecules.Proton) / waterVolume;
            var root = Math.Sqrt(free * free + 4 * WaterProduct);
            return free > 0 ? (free + root) / 2 : 2 * WaterProduct / (root - free);
        }
    }
}
