using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.api;
using com.ethnicthv.chemlab.engine.api.atom;
using com.ethnicthv.chemlab.engine.api.element;
using com.ethnicthv.chemlab.engine.api.molecule.group;
using com.ethnicthv.chemlab.engine.molecule.group.functional;

namespace com.ethnicthv.chemlab.engine.molecule
{
    /// <summary>
    /// The colors of the azo dyes that are not registered, chosen by the groups that decide it. They are written as alpha, red,
    /// green and blue.
    /// </summary>
    internal static class DyeColors
    {
        private const int Yellow = unchecked((int)0xF0F2B01C);
        private const int Orange = unchecked((int)0xF0F07818);
        private const int RedOrange = unchecked((int)0xF0E04A10);
        private const int Red = unchecked((int)0xF0D81838);

        /// <returns> null if it is not an azo dye </returns>
        public static int? Find(Molecule molecule)
        {
            if (molecule.IsSalt || !molecule.IsAromatic()) return null;
            var rings = molecule.GetAtomsInGroup(MoleculeGroup.Aromatic).Cast<AromaticFunctionalGroup>().ToList();
            var structure = molecule.GetFormula();
            if (!molecule.GetAtoms().Any(IsAzo)) return null;

            //Note: an acid makes the dyes of amines red, as methyl orange
            if (molecule.GetCharge() > 0) return Red;
            if (rings.Any(ring => rings.Any(other => other != ring && other.Atoms.Intersect(ring.Atoms).Any()))) return RedOrange;
            return molecule.GetAtoms().Any(atom => atom.GetElement() == Element.Oxygen && atom.FormalCharge < 0 &&
                                                   GetNeighbors(atom).Any(IsInRing)) ? Orange : Yellow;

            bool IsAzo(Atom atom) => atom.GetElement() == Element.Nitrogen && GetNeighbors(atom).Any(IsInRing) &&
                                     structure.GetAtomBonds(atom).Any(bond => bond.GetBondType() == Bond.BondType.Double &&
                                         bond.GetDestinationAtom().GetElement() == Element.Nitrogen &&
                                         GetNeighbors(bond.GetDestinationAtom()).Any(IsInRing));
            bool IsInRing(Atom atom) => rings.Any(ring => ring.Atoms.Contains(atom));
            IEnumerable<Atom> GetNeighbors(Atom atom) => structure.GetAtomBonds(atom).Select(bond => bond.GetDestinationAtom());
        }
    }
}
