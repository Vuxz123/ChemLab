using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.client.model.position.topology;
using com.ethnicthv.chemlab.engine.api;
using com.ethnicthv.chemlab.engine.api.atom;
using com.ethnicthv.chemlab.engine.api.element;
using com.ethnicthv.chemlab.engine.api.molecule.formula;

namespace com.ethnicthv.chemlab.client.model.bond
{
    /// <summary>
    /// Finds the bonds that are equal in reality, although a formula has to write one as double and another as single
    /// with a charge, as in sulfate. The double bond and the charge are shared by all of them.
    /// </summary>
    public class SharedBonds
    {
        private readonly HashSet<(Atom, Atom)> _bonds = new();

        public SharedBonds(IFormula formula)
        {
            foreach (var center in formula.GetAtoms())
            {
                //Note: an end with the same element that misses the same number of electrons is the same end
                var equalEnds = formula.GetAtomBonds(center)
                    .Where(bond => IsEnd(formula, bond.GetDestinationAtom()))
                    .GroupBy(bond => (bond.GetDestinationAtom().GetElement(),
                        FreeElectronPairs.GetOrder(bond) - bond.GetDestinationAtom().FormalCharge));
                foreach (var ends in equalEnds)
                {
                    var types = ends.Select(bond => bond.GetBondType()).ToList();
                    if (types.Count < 2 || types.All(type => type == types[0]) && types[0] != Bond.BondType.Aromatic)
                        continue;

                    foreach (var bond in ends)
                    {
                        _bonds.Add((center, bond.GetDestinationAtom()));
                        _bonds.Add((bond.GetDestinationAtom(), center));
                    }
                }
            }
        }

        public bool Contains(Bond bond)
        {
            return _bonds.Contains((bond.GetSourceAtom(), bond.GetDestinationAtom()));
        }

        private static bool IsEnd(IFormula formula, Atom atom)
        {
            return atom.GetElement() != Element.Hydrogen && formula.GetAtomBonds(atom).Count == 1;
        }
    }
}
