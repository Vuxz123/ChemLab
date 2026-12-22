using System.Linq;
using com.ethnicthv.chemlab.engine.api;
using com.ethnicthv.chemlab.engine.api.atom;
using com.ethnicthv.chemlab.engine.api.element;
using com.ethnicthv.chemlab.engine.api.molecule.formula;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.model.position.topology
{
    /// <summary>
    /// The electron pairs of an atom that are not in a bond. They push the bonds together, as in water.
    /// </summary>
    public static class FreeElectronPairs
    {
        public static int Count(IFormula formula, Atom atom)
        {
            var bonds = formula.GetAtomBonds(atom);
            var electrons = GetOuterElectrons(atom.GetElement()) - atom.FormalCharge - bonds.Sum(GetOrder);
            var pairs = Mathf.Max(0, Mathf.FloorToInt(electrons / 2));

            //Note: a nitrogen next to a double bond or an aromatic ring shares its pair with it, and becomes flat
            var isShared = atom.GetElement() == Element.Nitrogen && bonds.Count == 3 && bonds.Any(bond =>
                formula.GetAtomBonds(bond.GetDestinationAtom()).Any(next => next.GetBondType() != Bond.BondType.Single));
            return isShared ? 0 : pairs;
        }

        private static float GetOrder(Bond bond)
        {
            return bond.GetBondType() == Bond.BondType.Aromatic ? 1.5f : (float)bond.GetBondType();
        }

        private static int GetOuterElectrons(Element element)
        {
            return element switch
            {
                Element.Nitrogen or Element.Phosphorus or Element.Arsenic => 5,
                Element.Oxygen or Element.Sulfur or Element.Selenium => 6,
                Element.Chlorine or Element.Bromine or Element.Iodine => 7,
                _ => 0
            };
        }
    }
}
