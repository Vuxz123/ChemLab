using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.api;
using com.ethnicthv.chemlab.engine.api.atom;
using com.ethnicthv.chemlab.engine.api.element;
using com.ethnicthv.chemlab.engine.api.molecule.group;

namespace com.ethnicthv.chemlab.engine.molecule.group.detector
{
    /// <summary>
    /// An oxygen atom bonded to exactly one carbon atom and one hydrogen atom.
    /// </summary>
    public class Hydroxyl
    {
        public Atom Oxygen { get; private set; }
        public Atom Carbon { get; private set; }
        public Atom Hydrogen { get; private set; }

        /// <summary>
        /// The oxygen double bonded to the same carbon, null if there is none.
        /// With it, the group is a carboxylic acid; without it, an alcohol.
        /// </summary>
        public Atom CarbonylOxygen { get; private set; }

        public static IEnumerable<Hydroxyl> FindAll(DetectingContext context)
        {
            var structure = context.Molecule.GetFormula().GetStructure();
            foreach (var oxygen in context.AtomList.Where(atom => atom.GetElement() == Element.Oxygen))
            {
                var bonds = structure[oxygen];
                if (bonds.Count != 2) continue;

                var neighbors = bonds.Select(bond => bond.GetDestinationAtom()).ToList();
                var carbon = neighbors.Find(atom => atom.GetElement() == Element.Carbon);
                var hydrogen = neighbors.Find(atom => atom.GetElement() == Element.Hydrogen);
                if (carbon == null || hydrogen == null) continue;

                yield return new Hydroxyl
                {
                    Oxygen = oxygen,
                    Carbon = carbon,
                    Hydrogen = hydrogen,
                    CarbonylOxygen = FindCarbonylOxygen(structure[carbon])
                };
            }
        }

        private static Atom FindCarbonylOxygen(IReadOnlyList<Bond> carbonBonds)
        {
            if (carbonBonds.Count != 3) return null;
            return carbonBonds
                .Where(bond => bond.GetBondType() == Bond.BondType.Double)
                .Select(bond => bond.GetDestinationAtom())
                .FirstOrDefault(atom => atom.GetElement() == Element.Oxygen);
        }
    }
}
