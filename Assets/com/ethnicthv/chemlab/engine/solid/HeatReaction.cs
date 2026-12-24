using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.molecule;
using com.ethnicthv.chemlab.engine.reaction;
using com.ethnicthv.chemlab.engine.api.element;

namespace com.ethnicthv.chemlab.engine.solid
{
    /// <summary>
    /// What a dry solid does when it gets hot: it breaks up, it burns in the air, or something takes a part of another solid, as metals,
    /// charcoal and some gases do with oxygen. It never changes once created.
    /// </summary>
    public sealed class HeatReaction
    {
        // The part of a solid that breaks up in a second, once its gas can push the air away
        internal const double FastestPart = 0.3;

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

        /// <summary> null if it does not glow </summary>
        public readonly Combustion Combustion;

        /// <summary> Whether it takes oxygen from the air, that is not listed in the products </summary>
        public readonly bool NeedsAir;

        /// <summary> An oxide that something takes the oxygen of, sulfur, or a gas that is led over the solid, and how much of it for a mole. Null if there is none </summary>
        public readonly Molecule Other;

        public readonly double OtherCount;

        /// <summary> In whole numbers, with the oxygen from the air </summary>
        internal readonly ((Molecule Molecule, int Count)[] Reactants, (Molecule Molecule, int Count)[] Products) Equation;

        private readonly double _gibbs;
        private readonly SlowStart _start;
        private readonly double _gasCount;

        internal HeatReaction(Molecule solid, IReadOnlyList<(Molecule, double)> products, double enthalpy, double gibbs,
            double lowestTemperature, Combustion combustion = null, Molecule other = null, double otherCount = 0,
            bool needsAir = true, SlowStart start = null)
        {
            NeedsAir = needsAir && combustion != null && other == null;
            _start = start;
            Other = other;
            OtherCount = otherCount;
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
            var oxygen = !NeedsAir ? 0 : Products.Sum(product =>
                product.Count * product.Molecule.GetMolecularFormula().GetValueOrDefault(Element.Oxygen)) / 2;
            var factor = 1;
            while (factor < MostSolids && !(IsWhole(oxygen * factor) && IsWhole(OtherCount * factor) && Products.All(product => IsWhole(product.Count * factor)))) factor++;

            var reactants = new List<(Molecule, int)> { (Solid, factor) };
            if (Other != null) reactants.Add((Other, (int)Math.Round(OtherCount * factor)));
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
            if (_start != null) return Math.Min(FastestPart, _start.GetPart(temperature)) * moles;
            if (Other != null) return FastestPart * moles;
            if (NeedsAir) return Combustion.GetSpeed(Solid, moles);
            var pressure = GetPressure(temperature);
            return pressure < SmallestPressure ? 0 : FastestPart * Math.Min(1, pressure) * moles;
        }

        /// <summary>
        /// With a gas that is led over the solid, some of it stays as it is, as the reaction also goes back.
        /// </summary>
        /// <returns> The part of the gas that reacts at most, from 0 to 1 </returns>
        public double GetUsedPart(double temperature)
        {
            var entropy = (Enthalpy - _gibbs) / ReactionEnergy.StandardTemperature;
            //Note: each mole of these gases gives one of another gas
            var constant = Math.Exp((entropy * temperature - Enthalpy) / (ReactionEnergy.GasConstant * temperature * OtherCount));
            return double.IsInfinity(constant) ? 1 : constant / (1 + constant);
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
