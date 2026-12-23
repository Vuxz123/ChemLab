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
        private static readonly Element[] NobleGases =
            { Element.Neon, Element.Argon, Element.Krypton, Element.Xenon, Element.Radon, Element.Oganesson };

        public static int Count(IFormula formula, Atom atom)
        {
            var bonds = formula.GetAtomBonds(atom);
            var electrons = CountOuterElectrons(atom.GetElement()) - atom.FormalCharge - bonds.Sum(GetOrder);
            var pairs = Mathf.Max(0, Mathf.FloorToInt(electrons / 2));

            //Note: a nitrogen next to a double bond or an aromatic ring shares its pair with it, and becomes flat
            var isShared = atom.GetElement() == Element.Nitrogen && bonds.Count == 3 && bonds.Any(bond =>
                formula.GetAtomBonds(bond.GetDestinationAtom()).Any(next => next.GetBondType() != Bond.BondType.Single));
            return isShared ? 0 : pairs;
        }

        public static float GetOrder(Bond bond)
        {
            return bond.GetBondType() == Bond.BondType.Aromatic ? 1.5f : (float)bond.GetBondType();
        }

        /// <summary>
        /// Whether it is in the right part of the periodic table, from the group of boron to the noble gases.
        /// </summary>
        public static bool IsInMainGroup(Element element)
        {
            return CountOuterElectrons(element) > 0;
        }

        private static int CountOuterElectrons(Element element)
        {
            if (element < Element.Boron) return 0;

            var nobleGas = NobleGases.First(gas => gas >= element);
            var missing = nobleGas - element;
            return missing <= 5 ? 8 - missing : 0;
        }
    }
}
