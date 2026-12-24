using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.molecule;
using com.ethnicthv.chemlab.engine.reaction;
using com.ethnicthv.chemlab.engine.api.element;

namespace com.ethnicthv.chemlab.engine.solid
{
    /// <summary>
    /// What a dry solid does when it gets hot: it breaks up, it burns in the air, or a metal takes the oxygen of an oxide. It never
    /// changes once created.
    /// </summary>
    public sealed class HeatReaction
    {
        // The part of a solid that breaks up in a second, once its gas can push the air away
        private const double FastestPart = 0.3;

        // Less pressure than that, in atmospheres, would take hours
        private const double SmallestPressure = 0.001;

        // In an equation
        private const int MostSolids = 12;

        public readonly Molecule Solid;

        /// <summary> For a mole of the solid. Gases and other solids, without the oxygen that it takes from the air </summary>
        public readonly IReadOnlyList<(Molecule Molecule, double Count)> Products;

        /// <summary> In kJ for a mole of the solid, negative if it gives heat </summary>
        public readonly double Enthalpy;

        /// <summary> In kelvins, it is too slow below it </summary>
        public readonly double LowestTemperature;

        /// <summary> null if it breaks up without the air </summary>
        public readonly Combustion Combustion;

        /// <summary> The oxide that a metal takes the oxygen of, and how much of it for a mole. Null if there is none </summary>
        public readonly Molecule Oxide;

        public readonly double OxideCount;

        /// <summary> In whole numbers, with the oxygen from the air </summary>
        internal readonly ((Molecule Molecule, int Count)[] Reactants, (Molecule Molecule, int Count)[] Products) Equation;

        private readonly double _gibbs;
        private readonly double _gasCount;

        internal HeatReaction(Molecule solid, IReadOnlyList<(Molecule, double)> products, double enthalpy, double gibbs,
            double lowestTemperature, Combustion combustion = null, Molecule oxide = null, double oxideCount = 0)
        {
            Oxide = oxide;
            OxideCount = oxideCount;
            Solid = solid;
            Products = products;
            Enthalpy = enthalpy;
            LowestTemperature = lowestTemperature;
            Combustion = combustion;
            _gibbs = gibbs;
            _gasCount = Products.Where(product => !product.Molecule.IsSolid()).Sum(product => product.Count);
            Equation = FindEquation();
        }

        private ((Molecule, int)[], (Molecule, int)[]) FindEquation()
        {
            //Note: a metal takes both atoms of each molecule of oxygen
            var oxygen = Combustion == null || Oxide != null ? 0 : Products.Sum(product =>
                product.Count * product.Molecule.GetMolecularFormula().GetValueOrDefault(Element.Oxygen)) / 2;
            var factor = 1;
            while (factor < MostSolids && !(IsWhole(oxygen * factor) && IsWhole(OxideCount * factor) && Products.All(product => IsWhole(product.Count * factor)))) factor++;

            var reactants = new List<(Molecule, int)> { (Solid, factor) };
            if (Oxide != null) reactants.Add((Oxide, (int)Math.Round(OxideCount * factor)));
            if (oxygen > 0) reactants.Add((Molecules.Oxygen, (int)Math.Round(oxygen * factor)));
            return (reactants.ToArray(), Products.Select(product => (product.Molecule, (int)Math.Round(product.Count * factor))).ToArray());

            bool IsWhole(double count) => Math.Abs(count - Math.Round(count)) < 1E-6;
        }

        /// <param name="temperature"> In kelvins </param>
        /// <param name="moles"> How much of the solid there is </param>
        /// <returns> How many moles react in a second </returns>
        public double GetSpeed(double temperature, double moles)
        {
            if (temperature < LowestTemperature) return 0;
            if (Oxide != null) return FastestPart * moles;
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
