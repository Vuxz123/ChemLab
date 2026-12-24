using System;
using System.Collections.Generic;
using System.Linq;

namespace com.ethnicthv.chemlab.client.game.room
{
    /// <summary>
    /// Finds things by a part of their name, or by a formula with its atoms in any order: "CH3COOH".
    /// </summary>
    public static class NameSearch
    {
        /// <param name="getFormula"> It can be null </param>
        /// <returns> The best names come first </returns>
        public static List<T> Find<T>(IEnumerable<T> items, string text, Func<T, string> getName, Func<T, string> getFormula)
        {
            text = text.Trim();
            var atoms = ChemicalFormula.Count(text);
            return items.Where(item => Contains(getName(item), text) || HasFormula(getFormula(item)))
                .OrderBy(item => GetRank(getName(item), text))
                .ToList();

            bool HasFormula(string formula)
            {
                return formula != null && (Contains(formula, text) ||
                                           atoms != null && ChemicalFormula.HasSameAtoms(atoms, ChemicalFormula.Count(formula)));
            }
        }

        private static int GetRank(string name, string text)
        {
            if (name.Equals(text, StringComparison.OrdinalIgnoreCase)) return 0;
            return name.StartsWith(text, StringComparison.OrdinalIgnoreCase) ? 1 : 2;
        }

        private static bool Contains(string name, string text)
        {
            return name.IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }
}
