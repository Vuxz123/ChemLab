using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.api.atom;
using com.ethnicthv.chemlab.engine.api.element;
using com.ethnicthv.chemlab.engine.formula;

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

        /// <summary>
        /// What is left of a salt in water, with how many there are of each. Null if it is not a salt.
        /// </summary>
        public IReadOnlyList<(Molecule Ion, int Count)> Ions => _ions;

        /// <summary>
        /// The product of the concentrations of the ions in water full of this salt, each in moles for a liter of water and
        /// as many times as it is in the salt.
        /// </summary>
        public double SolubilityProduct => _solubilityProduct;

        /// <summary>
        /// How much of this salt dissolves in pure water, in moles for a liter.
        /// </summary>
        public double GetSolubility()
        {
            var product = _solubilityProduct / GetIonProduct(1);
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
