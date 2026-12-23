using System.Linq;
using System.Collections.Generic;
using com.ethnicthv.chemlab.engine.api.atom;
using com.ethnicthv.chemlab.engine.api.element;

namespace com.ethnicthv.chemlab.engine.molecule
{
    public partial class Molecule
    {
        /// <summary>
        /// Made of ions that are not bonded, as sodium chloride. It can hold water too.
        /// </summary>
        public bool IsSalt => _formula.GetParts().Count > 1;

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
