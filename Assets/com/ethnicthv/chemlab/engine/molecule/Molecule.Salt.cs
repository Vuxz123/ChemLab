using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.api.atom;
using com.ethnicthv.chemlab.engine.api.element;
using com.ethnicthv.chemlab.engine.formula;
using com.ethnicthv.chemlab.engine.reaction;

namespace com.ethnicthv.chemlab.engine.molecule
{
    public partial class Molecule
    {
        /// <summary>
        /// Made of ions that are not bonded, as sodium chloride. It can hold water too.
        /// </summary>
        public bool IsSalt => _formula.GetParts().Count > 1;

        private List<(Molecule Ion, int Count)> _ions;
        private double _solubilityProduct;

        // Of the product above, not a number until it is asked for. The product never changes once the Molecule is built
        private double _solubility = double.NaN;

        // Measured at other temperatures, with the natural logarithm of the product. From cold to hot, null if not known
        private (double Temperature, double Logarithm)[] _solubilityPoints;

        // Below it, a solution is so thin that the heat of dissolving tells how the solubility changes. The crystals of
        // other salts can hold water, and then it would even tell the opposite
        private const double MaxThinSolubility = 0.1;

        // Of liquid water, in kelvins
        private const double MinWaterTemperature = 250;
        private const double MaxWaterTemperature = 400;

        /// <summary>
        /// What is left of a salt in water, with how many there are of each. Null if it is not a salt.
        /// </summary>
        public IReadOnlyList<(Molecule Ion, int Count)> Ions => _ions;

        /// <summary>
        /// The product of the concentrations of the ions in water full of this salt, each in moles for a liter of water and
        /// as many times as it is in the salt. This one is at 25 degrees.
        /// </summary>
        public double SolubilityProduct => _solubilityProduct;

        /// <summary>
        /// The heat that a mole of this salt takes when it dissolves, in kJ. Negative if it gives heat, 0 if it is not known.
        /// Without published energies, it is estimated from the solubility, see <see cref="SaltEntropies"/>.
        /// </summary>
        public double DissolutionEnthalpy { get; private set; }

        /// <param name="temperature"> in kelvins </param>
        public double GetSolubilityProduct(double temperature)
        {
            temperature = Math.Clamp(temperature, MinWaterTemperature, MaxWaterTemperature);
            if (_solubilityPoints != null) return Math.Exp(FindLogarithm(temperature));
            if (DissolutionEnthalpy == 0 || GetSolubility() > MaxThinSolubility) return _solubilityProduct;

            return _solubilityProduct * Math.Exp(DissolutionEnthalpy / ReactionEnergy.GasConstant *
                                                 (1 / ReactionEnergy.StandardTemperature - 1 / temperature));
        }

        /// <summary>
        /// On the straight line between the two nearest points, as the logarithm changes evenly with 1/temperature. Beyond
        /// the first and the last one, it does not change.
        /// </summary>
        private double FindLogarithm(double temperature)
        {
            temperature = Math.Clamp(temperature, _solubilityPoints[0].Temperature, _solubilityPoints[^1].Temperature);
            var next = 1;
            while (next < _solubilityPoints.Length - 1 && _solubilityPoints[next].Temperature < temperature) next++;

            var (cold, hot) = (_solubilityPoints[next - 1], _solubilityPoints[next]);
            var part = (1 / cold.Temperature - 1 / temperature) / (1 / cold.Temperature - 1 / hot.Temperature);
            return cold.Logarithm + part * (hot.Logarithm - cold.Logarithm);
        }

        /// <summary>
        /// How much of this salt dissolves in pure water at 25 degrees, in moles for a liter.
        /// </summary>
        public double GetSolubility()
        {
            //Note: threads can do this at the same time, but all of them find the same
            if (double.IsNaN(_solubility)) _solubility = GetSolubilityOf(_solubilityProduct);
            return _solubility;
        }

        /// <param name="temperature"> in kelvins </param>
        public double GetSolubility(double temperature)
        {
            return GetSolubilityOf(GetSolubilityProduct(temperature));
        }

        private double GetSolubilityOf(double solubilityProduct)
        {
            var product = solubilityProduct / GetIonProduct(1);
            return Math.Pow(product, 1.0 / _ions.Where(entry => entry.Ion.IsIon()).Sum(entry => entry.Count));
        }

        /// <summary>
        /// The product of the concentrations of the ions with this much dissolved salt.
        /// </summary>
        private double GetIonProduct(double solubility)
        {
            return _ions.Where(entry => entry.Ion.IsIon())
                .Aggregate(1.0, (product, entry) => product * Math.Pow(entry.Count * solubility, entry.Count));
        }

        internal static Molecule CreateSalt(params (Molecule Ion, int Count)[] ions)
        {
            var parts = ions.SelectMany(entry => Enumerable.Repeat(entry.Ion._formula, entry.Count));
            var salt = Builder.Create(true).Structure(Formula.CreateSeparate(parts)).Build();
            //Note: new ions are not registered, so the salt has to use the ones that are already in the mixture
            if (salt.IsNovel()) salt._ions = ions.ToList();
            return salt;
        }

        private static List<(Molecule, int)> FindIons(Formula formula)
        {
            return formula.SplitParts().GroupBy(part => part.Serialize())
                .Select(same => (Builder.Create(true).Structure(same.First()).Build(), same.Count())).ToList();
        }

        /// <summary>
        /// The ions one after the other, the positive ones first: Ca3(PO4)2, and CuSO4·5H2O with water.
        /// </summary>
        private string WriteSaltFormula(bool subscript)
        {
            var parts = _formula.GetParts()
                .Select(part => (Charge: part.Sum(atom => atom.FormalCharge), Text: WritePart(part, subscript), part.Count))
                .OrderByDescending(part => part.Charge).GroupBy(part => (part.Text, IsIon: part.Charge != 0)).ToList();

            var ions = parts.Where(part => part.Key.IsIon).Select(part =>
            {
                var needsBrackets = part.Count() > 1 && part.First().Count > 1;
                return (needsBrackets ? "(" + part.Key.Text + ")" : part.Key.Text) + WriteCount(part.Count(), subscript);
            });
            var others = parts.Where(part => !part.Key.IsIon)
                .Select(part => "·" + (part.Count() > 1 ? part.Count().ToString() : "") + part.Key.Text);
            return string.Concat(ions.Concat(others));
        }

        private static string WritePart(IReadOnlyList<Atom> atoms, bool subscript)
        {
            //Note: as usual for ions, hydrogen is the last one there: OH and NH4, but H2O
            var isIon = atoms.Sum(atom => atom.FormalCharge) != 0;
            return string.Concat(atoms.GroupBy(atom => atom.GetElement())
                .OrderBy(element => isIon && element.Key == Element.Hydrogen)
                .ThenBy(element => element.First().GetProperty().Electronegativity)
                .Select(element => element.First().GetProperty().Symbol + WriteCount(element.Count(), subscript)));
        }

        private static string WriteCount(int count, bool subscript)
        {
            if (count == 1) return "";
            return subscript ? "<sub>" + count + "</sub>" : count.ToString();
        }
    }
}
