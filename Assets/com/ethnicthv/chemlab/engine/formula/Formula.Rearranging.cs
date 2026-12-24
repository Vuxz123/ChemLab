using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.api;
using com.ethnicthv.chemlab.engine.api.atom;
using com.ethnicthv.chemlab.engine.api.molecule.formula;

namespace com.ethnicthv.chemlab.engine.formula
{
    public partial class Formula
    {
        /// <summary>
        /// What some formulas become when bonds between their atoms break and others are made. All of their atoms are in the
        /// result, so nothing can get lost. The formulas stay as they are.
        /// </summary>
        /// <param name="formulas"> They must not share atoms </param>
        /// <param name="replaced"> Atoms that get another charge, null if there are none </param>
        public static List<Formula> Rearrange(IEnumerable<Formula> formulas, IEnumerable<(Atom, Atom)> broken,
            IEnumerable<(Atom, Atom, Bond.BondType)> made, IReadOnlyDictionary<Atom, Atom> replaced = null)
        {
            var structure = new Dictionary<Atom, List<Bond>>();
            var sides = new List<DoubleBondSides>();
            foreach (var formula in formulas)
            {
                foreach (var (atom, bonds) in formula.CloneStructure()) structure.Add(atom, bonds);
                sides.AddRange(formula._sides);
            }

            foreach (var (first, second) in broken)
            {
                structure[first].RemoveAll(bond => bond.GetDestinationAtom() == second);
                structure[second].RemoveAll(bond => bond.GetDestinationAtom() == first);
            }

            foreach (var (first, second, type) in made) FormulaHelper.AddBondToStructure(first, second, structure, type);

            if (replaced != null)
            {
                Atom Find(Atom atom) => replaced.TryGetValue(atom, out var other) ? other : atom;
                structure = structure.ToDictionary(entry => Find(entry.Key), entry => entry.Value
                    .Select(bond => new Bond(Find(entry.Key), Find(bond.GetDestinationAtom()), bond.GetBondType())).ToList());
            }

            var result = new Formula(structure, structure.Keys.First());
            result._sides.AddRange(sides);
            //Note: read again to have atoms of their own, as the new molecules can react with the old ones
            return result.SplitParts().Select(part => Deserialize(part.Serialize())).ToList();
        }
    }
}
