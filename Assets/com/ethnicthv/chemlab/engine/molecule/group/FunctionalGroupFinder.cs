using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.api;
using com.ethnicthv.chemlab.engine.api.atom;
using com.ethnicthv.chemlab.engine.api.element;
using com.ethnicthv.chemlab.engine.api.molecule.formula;
using com.ethnicthv.chemlab.engine.api.molecule.group;
using com.ethnicthv.chemlab.engine.molecule.group.functional;

namespace com.ethnicthv.chemlab.engine.molecule.group
{
    /// <summary>
    /// Finds the functional groups of a formula. The result depends only on the formula, so it is found once, when the
    /// Molecule is built. Charged atoms are not part of any group but diazonium, as they react in another way.
    /// </summary>
    public class FunctionalGroupFinder
    {
        private readonly IReadOnlyDictionary<Atom, IReadOnlyList<Bond>> _structure;
        private readonly Dictionary<MoleculeGroup, List<IFunctionalGroup>> _groups = new();

        private readonly List<Ring> _aromaticRings;

        private FunctionalGroupFinder(IFormula formula)
        {
            _structure = formula.GetStructure();
            _aromaticRings = formula.GetRings().Where(ring => ring.IsAromatic).ToList();
            foreach (var ring in _aromaticRings)
            {
                Add(MoleculeGroup.Aromatic, new AromaticFunctionalGroup(ring.Atoms));
            }
        }

        public static Dictionary<MoleculeGroup, List<IFunctionalGroup>> Find(IFormula formula)
        {
            var finder = new FunctionalGroupFinder(formula);
            foreach (var atom in finder._structure.Keys.Where(atom => atom.FormalCharge == 0))
            {
                finder.CheckAtom(atom);
            }

            finder.CheckDiazonium();
            finder.CheckCarbonBonds();
            return finder._groups;
        }

        private void CheckAtom(Atom atom)
        {
            switch (atom.GetElement())
            {
                case Element.Carbon:
                    CheckCarbon(atom);
                    break;
                //Note: in an aromatic ring their free electrons belong to the ring, so they do not react as an ether or amine
                case Element.Oxygen when !IsInAromaticRing(atom):
                    CheckOxygen(atom);
                    break;
                case Element.Nitrogen when !IsInAromaticRing(atom):
                    CheckNitrogen(atom);
                    break;
                case Element.Fluorine:
                case Element.Chlorine:
                case Element.Bromine:
                case Element.Iodine:
                    CheckHalogen(atom);
                    break;
            }
        }

        private void CheckCarbon(Atom carbon)
        {
            var nitrogen = GetNeighbors(carbon, Bond.BondType.Triple).FirstOrDefault(IsNeutral(Element.Nitrogen));
            if (nitrogen != null) Add(MoleculeGroup.Nitrile, new NitrileFunctionalGroup(carbon, nitrogen));

            if (IsCarbonyl(carbon, out var carbonylOxygen)) CheckCarbonyl(carbon, carbonylOxygen);
        }

        /// <summary>
        /// A carbonyl carbon has one group only, the most senior one that fits.
        /// </summary>
        private void CheckCarbonyl(Atom carbon, Atom carbonylOxygen)
        {
            var substituents = GetNeighbors(carbon, Bond.BondType.Single).ToList();
            if (substituents.Any(atom => atom.FormalCharge != 0)) return;

            Atom anhydrideOxygen = null;
            Atom esterOxygen = null;
            foreach (var oxygen in substituents.Where(IsNeutral(Element.Oxygen)))
            {
                var other = GetNeighbors(oxygen).FirstOrDefault(atom => atom != carbon);
                if (other == null) continue;

                if (other.GetElement() == Element.Hydrogen)
                {
                    Add(MoleculeGroup.CarboxylicAcid,
                        new CarboxylFunctionalGroup(carbon, carbonylOxygen, oxygen, other));
                    return;
                }

                if (other.GetElement() != Element.Carbon) continue;
                if (IsCarbonyl(other, out _)) anhydrideOxygen ??= oxygen;
                else esterOxygen ??= oxygen;
            }

            var halogen = substituents.FirstOrDefault(IsHalogen);
            var nitrogen = substituents.FirstOrDefault(IsNeutral(Element.Nitrogen));

            if (anhydrideOxygen != null)
            {
                //Note: both carbonyls share the oxygen, so only the first one adds the group
                if (!IsAnhydrideFound(anhydrideOxygen))
                {
                    Add(MoleculeGroup.AcidAnhydride, new AcylFunctionalGroup(carbon, carbonylOxygen, anhydrideOxygen));
                }
            }
            else if (esterOxygen != null)
            {
                Add(MoleculeGroup.Ester, new AcylFunctionalGroup(carbon, carbonylOxygen, esterOxygen));
            }
            else if (halogen != null)
            {
                Add(MoleculeGroup.AcylHalide, new AcylFunctionalGroup(carbon, carbonylOxygen, halogen));
            }
            else if (nitrogen != null)
            {
                Add(MoleculeGroup.Amide,
                    new AmideFunctionalGroup(carbon, carbonylOxygen, nitrogen, CountHydrogens(nitrogen)));
            }
            else if (CountHydrogens(carbon) > 0)
            {
                Add(MoleculeGroup.Aldehyde, new CarbonylFunctionalGroup(carbon, carbonylOxygen));
            }
            else if (CountCarbons(carbon) == 2)
            {
                Add(MoleculeGroup.Ketone, new CarbonylFunctionalGroup(carbon, carbonylOxygen));
            }
        }

        private void CheckOxygen(Atom oxygen)
        {
            var neighbors = GetNeighbors(oxygen, Bond.BondType.Single).ToList();
            if (neighbors.Count != 2) return;

            var carbons = neighbors.Where(atom => atom.GetElement() == Element.Carbon).ToList();
            if (carbons.Count == 0 || carbons.Any(carbon => IsCarbonyl(carbon, out _))) return;

            if (carbons.Count == 2)
            {
                Add(MoleculeGroup.Ether, new EtherFunctionalGroup(oxygen));
                return;
            }

            var hydrogen = neighbors.Find(atom => atom.GetElement() == Element.Hydrogen);
            if (hydrogen == null) return;
            Add(IsInAromaticRing(carbons[0]) ? MoleculeGroup.Phenol : MoleculeGroup.Alcohol,
                new AlcoholFunctionalGroup(carbons[0], oxygen, hydrogen, CountCarbons(carbons[0])));
        }

        private void CheckNitrogen(Atom nitrogen)
        {
            var neighbors = GetNeighbors(nitrogen, Bond.BondType.Single).ToList();
            var hydrogens = CountHydrogens(nitrogen);
            var carbons = CountCarbons(nitrogen);
            if (neighbors.Count != 3 || carbons == 0 || carbons + hydrogens != 3) return;
            if (neighbors.Any(atom => IsCarbonyl(atom, out _))) return;

            Add(MoleculeGroup.Amine, new AmineFunctionalGroup(nitrogen, hydrogens));
        }

        private void CheckDiazonium()
        {
            foreach (var nitrogen in _structure.Keys.Where(atom => atom.GetElement() == Element.Nitrogen && atom.FormalCharge == 1))
            {
                var outer = GetNeighbors(nitrogen, Bond.BondType.Triple).FirstOrDefault(IsNeutral(Element.Nitrogen));
                var carbon = GetNeighbors(nitrogen, Bond.BondType.Single).FirstOrDefault(IsInAromaticRing);
                if (outer != null && carbon != null)
                    Add(MoleculeGroup.Diazonium, new DiazoniumFunctionalGroup(carbon, nitrogen, outer));
            }
        }

        private void CheckHalogen(Atom halogen)
        {
            var carbon = GetNeighbors(halogen, Bond.BondType.Single)
                .FirstOrDefault(atom => atom.GetElement() == Element.Carbon);
            if (carbon == null || IsCarbonyl(carbon, out _)) return;

            Add(MoleculeGroup.Halide, new HalideFunctionalGroup(carbon, halogen, CountCarbons(carbon)));
        }

        private void CheckCarbonBonds()
        {
            var checkedAtoms = new HashSet<Atom>();
            foreach (var (atom, bonds) in _structure)
            {
                checkedAtoms.Add(atom);
                if (atom.GetElement() != Element.Carbon) continue;

                foreach (var bond in bonds)
                {
                    //Note: a bond is listed by both of its atoms
                    var other = bond.GetDestinationAtom();
                    if (other.GetElement() != Element.Carbon || checkedAtoms.Contains(other)) continue;
                    if (_aromaticRings.Any(ring => ring.Atoms.Contains(atom) && ring.Atoms.Contains(other))) continue;

                    if (bond.GetBondType() == Bond.BondType.Double)
                        Add(MoleculeGroup.Alkene, new UnsaturatedFunctionalGroup(atom, other));
                    else if (bond.GetBondType() == Bond.BondType.Triple)
                        Add(MoleculeGroup.Alkyne, new UnsaturatedFunctionalGroup(atom, other));
                }
            }
        }

        private void Add(MoleculeGroup group, IFunctionalGroup functionalGroup)
        {
            if (!_groups.TryGetValue(group, out var found)) _groups.Add(group, found = new List<IFunctionalGroup>());
            found.Add(functionalGroup);
        }

        private bool IsAnhydrideFound(Atom oxygen)
        {
            return _groups.TryGetValue(MoleculeGroup.AcidAnhydride, out var found) &&
                   found.Any(group => ((AcylFunctionalGroup)group).LeavingAtom == oxygen);
        }

        /// <summary>
        /// A carbon with a double bonded oxygen and two other atoms, so not the one of carbon dioxide.
        /// </summary>
        private bool IsCarbonyl(Atom atom, out Atom oxygen)
        {
            oxygen = null;
            if (atom.GetElement() != Element.Carbon || _structure[atom].Count != 3) return false;
            oxygen = GetNeighbors(atom, Bond.BondType.Double).FirstOrDefault(IsNeutral(Element.Oxygen));
            return oxygen != null;
        }

        private bool IsInAromaticRing(Atom atom)
        {
            return _aromaticRings.Any(ring => ring.Atoms.Contains(atom));
        }

        private int CountCarbons(Atom atom)
        {
            return GetNeighbors(atom).Count(neighbor => neighbor.GetElement() == Element.Carbon);
        }

        private int CountHydrogens(Atom atom)
        {
            return GetNeighbors(atom).Count(neighbor => neighbor.GetElement() == Element.Hydrogen);
        }

        private IEnumerable<Atom> GetNeighbors(Atom atom)
        {
            return _structure[atom].Select(bond => bond.GetDestinationAtom());
        }

        private IEnumerable<Atom> GetNeighbors(Atom atom, Bond.BondType bondType)
        {
            return _structure[atom].Where(bond => bond.GetBondType() == bondType)
                .Select(bond => bond.GetDestinationAtom());
        }

        private static System.Func<Atom, bool> IsNeutral(Element element)
        {
            return atom => atom.GetElement() == element && atom.FormalCharge == 0;
        }

        private static bool IsHalogen(Atom atom)
        {
            return atom.GetElement() is Element.Fluorine or Element.Chlorine or Element.Bromine or Element.Iodine;
        }
    }
}
