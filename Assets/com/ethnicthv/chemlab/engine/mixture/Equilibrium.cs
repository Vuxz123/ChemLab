using System;
using System.Linq;
using com.ethnicthv.chemlab.engine.molecule;

namespace com.ethnicthv.chemlab.engine.mixture
{
    /// <summary>
    /// A reaction in water that can go both ways, until the concentrations reach the equilibrium constant. The Molecules
    /// are the ones that a Mixture has. It never changes once created.
    /// </summary>
    public sealed class Equilibrium
    {
        private const int BisectionSteps = 60;

        public readonly (Molecule Molecule, int Count)[] Reactants;
        public readonly (Molecule Molecule, int Count)[] Products;

        /// <summary>
        /// In kJ for a mole of the reaction, negative if it gives heat. The gases that dissolve in water are counted as if
        /// they stayed there.
        /// </summary>
        public readonly double Enthalpy;

        // In atmospheres. Boiling water keeps none, but a reaction needs a number
        private const double LeastGas = 0.001;

        private readonly Func<double, double> _getConstant;

        /// <param name="getConstant"> The equilibrium constant at a temperature in kelvins </param>
        /// <param name="enthalpy"> In kJ for a mole of the reaction, with the energy of gases that leave the water </param>
        public Equilibrium((Molecule, int)[] reactants, (Molecule, int)[] products, Func<double, double> getConstant,
            double enthalpy)
        {
            Reactants = reactants;
            Products = products;
            _getConstant = getConstant;
            Enthalpy = enthalpy + GetDissolutionEnthalpy(products) - GetDissolutionEnthalpy(reactants);
        }

        private static double GetDissolutionEnthalpy((Molecule Molecule, int Count)[] side)
        {
            return side.Sum(entry => entry.Count * entry.Molecule.GasDissolutionEnthalpy);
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
            Span<Part> products = stackalloc Part[Products.Length];
            Span<Part> reactants = stackalloc Part[Reactants.Length];
            products = products[..ReadParts(mixture, waterVolume, Products, products)];
            reactants = reactants[..ReadParts(mixture, waterVolume, Reactants, reactants)];

            var isTooFar = IsTooFar(products, reactants, waterVolume, 0, constant);
            var possible = isTooFar ? 0 : GetPossibleMoles(mixture);
            if (!isTooFar && (possible <= 0 || !IsTooFar(products, reactants, waterVolume, possible, constant))) return possible;

            var low = isTooFar ? -GetPossibleMolesBack(mixture) : 0;
            var high = possible;
            for (var i = 0; i < BisectionSteps; i++)
            {
                var middle = (low + high) / 2;
                //Note: there is no number between them anymore
                if (middle == low || middle == high) return middle;
                if (IsTooFar(products, reactants, waterVolume, middle, constant)) high = middle;
                else low = middle;
            }

            return (low + high) / 2;
        }

        /// <summary>
        /// Whether there is too much of the products.
        /// </summary>
        public bool IsTooFar(Mixture mixture, double waterVolume)
        {
            Span<Part> products = stackalloc Part[Products.Length];
            Span<Part> reactants = stackalloc Part[Reactants.Length];
            products = products[..ReadParts(mixture, waterVolume, Products, products)];
            reactants = reactants[..ReadParts(mixture, waterVolume, Reactants, reactants)];
            return IsTooFar(products, reactants, waterVolume, 0, _getConstant(mixture.GetTemperature()));
        }

        //Note: after some more moles of the reaction
        private static bool IsTooFar(ReadOnlySpan<Part> products, ReadOnlySpan<Part> reactants, double waterVolume,
            double moles, double constant)
        {
            return GetProduct(products, waterVolume, moles) > constant * GetProduct(reactants, waterVolume, -moles);
        }

        /// <summary>
        /// Read what the equilibrium needs to know of each Molecule, as looking for it at every step takes much longer.
        /// </summary>
        /// <returns> How many of them make a difference </returns>
        private static int ReadParts(Mixture mixture, double waterVolume, (Molecule Molecule, int Count)[] side,
            Span<Part> parts)
        {
            var length = 0;
            foreach (var (molecule, count) in side)
            {
                //Note: there is always enough of them, or they leave as bubbles, so their amount makes no difference
                var isGas = IsGas(molecule, mixture);
                if (molecule.IsSolid() || molecule.IsColloid || molecule == Molecules.Water || (isGas && !molecule.IsSolubleGas)) continue;

                var isHydroxide = molecule == Molecules.Hydroxide;
                parts[length++] = new Part(mixture.GetMoles(molecule), count, isHydroxide,
                    isHydroxide ? mixture.GetMoles(Molecules.Proton) / waterVolume : 0,
                    isHydroxide ? Mixture.GetWaterProduct(mixture.GetTemperature()) : 0,
                    isGas, isGas ? molecule.GetGasSolubility(mixture.GetTemperature()) : 0, isGas ? GetMostGas(molecule, mixture) : 1);
            }

            return length;
        }

        private static double GetProduct(ReadOnlySpan<Part> side, double waterVolume, double moles)
        {
            var product = 1.0;
            foreach (ref readonly var part in side)
            {
                var concentration = part.GetConcentration(waterVolume, part.Count * moles);
                //Note: compared to the gas above the water, as the energies are the ones of a gas
                if (part.IsGas) concentration = GetGasPart(concentration, part.GasSolubility, part.MostGas);
                for (var n = 0; n < part.Count; n++) product *= concentration;
            }

            return product;
        }

        private static double GetGasPart(double concentration, double solubility, double most)
        {
            return concentration >= solubility * most ? most : concentration / solubility;
        }

        /// <returns> The pressure that the gas has when the water is full of it, in atmospheres </returns>
        private static double GetMostGas(Molecule molecule, Mixture mixture)
        {
            var pressure = mixture.Pressure;
            //Note: with more, the part of the steam is left out, as it would make a gas in nearly boiling water far too strong
            if (pressure >= 1) return pressure;
            var temperature = mixture.GetTemperature();
            var open = molecule.GetGasSolubility(temperature);
            return open <= 0 ? pressure : Math.Max(LeastGas, molecule.GetGasSolubility(temperature, pressure) / open);
        }

        public static bool IsGas(Molecule molecule, Mixture mixture)
        {
            if (molecule.BoilsWithOthers) return mixture.IsAllGas(molecule);
            return mixture.GetBoilingPoint(molecule) < mixture.GetTemperature();
        }

        /// <summary> A Molecule of one side, as it is in the Mixture before the reaction </summary>
        private readonly struct Part
        {
            public readonly int Count;
            public readonly bool IsGas;
            public readonly double GasSolubility;
            public readonly double MostGas;

            private readonly double _moles;
            private readonly bool _isHydroxide;
            private readonly double _protons;
            private readonly double _waterProduct;

            /// <param name="protons"> The concentration of the protons, only needed for hydroxide </param>
            /// <param name="waterProduct"> See <see cref="Mixture.GetWaterProduct"/>, only needed for hydroxide </param>
            public Part(double moles, int count, bool isHydroxide, double protons, double waterProduct,
                bool isGas, double gasSolubility, double mostGas)
            {
                MostGas = mostGas;
                _moles = moles;
                Count = count;
                _isHydroxide = isHydroxide;
                _protons = protons;
                _waterProduct = waterProduct;
                IsGas = isGas;
                GasSolubility = gasSolubility;
            }

            public double GetConcentration(double waterVolume, double added)
            {
                var concentration = (_moles + added) / waterVolume;
                if (!_isHydroxide) return Math.Max(0, concentration);

                //Note: an acid takes the hydroxide away, so a hydroxide dissolves in it
                var free = concentration - _protons;
                var root = Math.Sqrt(free * free + 4 * _waterProduct);
                return free > 0 ? (free + root) / 2 : 2 * _waterProduct / (root - free);
            }
        }
    }
}
