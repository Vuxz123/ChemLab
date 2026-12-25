using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.client.api.core;
using com.ethnicthv.chemlab.engine.equation;
using com.ethnicthv.chemlab.engine.molecule;

namespace com.ethnicthv.chemlab.client.ui.notebook
{
    /// <summary>
    /// Finds the one compound that the player means with an id, a name or a formula.
    /// </summary>
    public static class CompoundFinder
    {
        /// <returns> Either the compound or what is wrong </returns>
        public static (Molecule Molecule, string Error) Find(ITranslator translator, IReadOnlyList<Molecule> all, string text)
        {
            text = text.Trim();
            var named = all.FirstOrDefault(molecule => molecule.GetFullID() == text) ??
                        all.FirstOrDefault(molecule => IsSame(CompoundDetails.WriteName(translator, molecule), text));
            if (named != null) return (named, null);
            var found = all.Where(molecule => TextbookFormula.Write(molecule) + molecule.GetSerializedCharge(false) == text).ToList();
            return found.Count switch
            {
                0 => (null, UiText.NoSuchCompound),
                1 => (found[0], null),
                _ => (null, UiText.SeveralCompounds)
            };
        }

        private static bool IsSame(string name, string text) => name.Equals(text, StringComparison.OrdinalIgnoreCase);
    }
}
