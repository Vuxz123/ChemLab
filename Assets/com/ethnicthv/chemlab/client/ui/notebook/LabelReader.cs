using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using com.ethnicthv.chemlab.client.api.core;
using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.game.room;
using com.ethnicthv.chemlab.engine.molecule;

namespace com.ethnicthv.chemlab.client.ui.notebook
{
    /// <summary>
    /// Finds the substance that a label means: "0.1 M HCl", "Dilute Sulfuric Acid" or "copper sulfate". It believes the label,
    /// whatever is in the vessel.
    /// </summary>
    public static class LabelReader
    {
        // How much of it there is, and that it is in water
        private static readonly Regex Extras = new(
            @"\d+([.,]\d+)?\s*(mol/L|mmol/L|g/L|mL|M|N|L|g|%)(?![A-Za-z])|\b(dilute|diluted|concentrated|conc\.?|solution|aqueous|pure)\b|\((aq|s|l)\)",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        /// <returns> Either the substance or what is wrong </returns>
        public static (Molecule Molecule, string Error) Find(ITranslator translator, IReadOnlyList<Molecule> all, string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return (null, UiText.IsMissing);
            var jar = SubstanceCatalog.GetAll(translator, all)
                .FirstOrDefault(substance => substance.Name.Equals(text.Trim(), StringComparison.OrdinalIgnoreCase));
            //Note: an indicator is not one substance that can be counted, and nobody knows what the unknown acid is
            if (jar != null) return jar.Secret != null || jar.Formula == "" ? (null, UiText.NotRecognized) : (jar.Molecule, null);

            var found = CompoundFinder.Find(translator, all, text);
            if (found.Molecule != null || found.Error == UiText.SeveralCompounds) return found;
            var name = Regex.Replace(Extras.Replace(text, " "), @"\s+", " ").Trim(' ', ',', '-', ':');
            if (name == "") return (null, UiText.NotRecognized);
            found = CompoundFinder.Find(translator, all, name);
            if (found.Molecule != null || found.Error == UiText.SeveralCompounds) return found;
            return FindByAtoms(all, name);
        }

        private static (Molecule, string) FindByAtoms(IEnumerable<Molecule> all, string formula)
        {
            var atoms = ChemicalFormula.Count(formula);
            if (atoms == null) return (null, UiText.NotRecognized);
            var found = all.Where(molecule => !molecule.IsIon() && !molecule.IsHypothetical() &&
                                              ChemicalFormula.HasSameAtoms(atoms, ChemicalFormula.Count(molecule.GetSerlializedMolecularFormula(false)))).ToList();
            return found.Count switch
            {
                0 => (null, UiText.NotRecognized),
                1 => (found[0], null),
                _ => (null, UiText.SeveralCompounds)
            };
        }
    }
}
