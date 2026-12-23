using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using com.ethnicthv.chemlab.client.model.bond;
using com.ethnicthv.chemlab.engine.api.atom;
using com.ethnicthv.chemlab.engine.api.molecule.formula;

namespace com.ethnicthv.chemlab.client.model
{
    /// <summary>
    /// The charge shown next to an atom.
    /// </summary>
    public readonly struct ChargeLabel
    {
        public readonly GenericAtomModel Atom;
        public readonly string Text;

        private ChargeLabel(GenericAtomModel atom, string text)
        {
            Atom = atom;
            Text = text;
        }

        /// <summary>
        /// The charges of bonded atoms are only a way to count electrons, so they are added up and shown on the atom in the
        /// middle: 2- on the sulfur of sulfate, 2+ on the metal of a complex, and nothing on a nitro group.
        /// </summary>
        public static IEnumerable<ChargeLabel> Find(IFormula formula, SharedBonds sharedBonds,
            IReadOnlyDictionary<Atom, GenericAtomModel> models)
        {
            var found = new HashSet<Atom>();
            foreach (var start in formula.GetAtoms().Where(atom => atom.FormalCharge != 0 && models.ContainsKey(atom)))
            {
                if (!found.Add(start)) continue;

                var group = new List<Atom> { start };
                for (var i = 0; i < group.Count; i++)
                {
                    group.AddRange(formula.GetAtomBonds(group[i])
                        .Where(bond => bond.GetDestinationAtom().FormalCharge != 0 || sharedBonds.Contains(bond))
                        .Select(bond => bond.GetDestinationAtom()).Where(found.Add));
                }

                var charge = group.Sum(atom => atom.FormalCharge);
                if (Math.Abs(charge) < 0.01f) continue;

                var middle = group.OrderByDescending(atom => formula.GetAtomBonds(atom)
                    .Count(bond => group.Contains(bond.GetDestinationAtom()))).First();
                yield return new ChargeLabel(models[middle], Write(charge));
            }
        }

        private static string Write(float charge)
        {
            var amount = Math.Abs(charge);
            var number = Math.Abs(amount - 1) < 0.01f ? "" : amount.ToString("0.##", CultureInfo.InvariantCulture);
            //Note: a hyphen is too short to read as a minus
            return number + (charge < 0 ? "–" : "+");
        }
    }
}
