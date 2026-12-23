using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using com.ethnicthv.chemlab.engine.api;
using com.ethnicthv.chemlab.engine.api.atom;
using com.ethnicthv.chemlab.engine.api.element;
using com.ethnicthv.chemlab.engine.api.error.formula;
using com.ethnicthv.chemlab.engine.api.molecule.formula;

namespace com.ethnicthv.chemlab.engine.formula
{
    public partial class Formula : IFormula
    {
        private Dictionary<Atom, List<Bond>> _structure;

        // <-- mutate by adding Atom to the structure -->
        private Atom _startAtom;
        // <-- end -->

        // <-- found in the structure when needed, null after a change of the bonds -->
        private IReadOnlyList<Ring> _rings;
        private IReadOnlyList<IReadOnlyList<Atom>> _parts;
        // <-- end -->

        public bool IsAromatic => GetRings().Any(ring => ring.IsAromatic);
        public bool IsCyclic => GetRings().Count > 0;

        private Atom _currentAtom;
        private string _optimumFrownsCode;

        private Formula()
        {
            _startAtom = null;
            _structure = new Dictionary<Atom, List<Bond>>();
        }

        private Formula(Atom startAtom)
        {
            _startAtom = startAtom;
            _structure = new Dictionary<Atom, List<Bond>>();
            _currentAtom = startAtom;
            _structure.Add(startAtom, new List<Bond>());
        }

        private Formula(Dictionary<Atom, List<Bond>> structure, Atom startAtom)
        {
            _structure = structure;
            _startAtom = startAtom;
        }

        public object Clone()
        {
            var formula = new Formula
            {
                _structure = CloneStructure()
            };

            formula._rings = _rings;
            formula._parts = _parts;
            formula._startAtom = _startAtom;
            formula._currentAtom = _currentAtom;
            formula._optimumFrownsCode = null;
            formula._sides.AddRange(_sides);

            return formula;
        }

        public Atom GetCurrentAtom()
        {
            return _currentAtom;
        }

        public static Formula CreateInstance(Dictionary<Atom, List<Bond>> structure, Atom startAtom)
        {
            return new Formula(structure, startAtom);
        }

        public static Formula CreateNewFormula(Atom startAtom)
        {
            var formula = new Formula
            {
                _startAtom = startAtom,
                _currentAtom = startAtom
            };
            formula._structure.Add(startAtom, new List<Bond>());
            return formula;
        }

        public static Formula CreateNewCarbonFormula()
        {
            return CreateNewFormula(new Atom(Element.Carbon));
        }

        public static Formula CreateNewChainCarbonFormula(int length)
        {
            var formula = CreateNewFormula(new Atom(Element.Carbon));
            for (var i = 0; i < length - 1; i++)
            {
                formula.AddAtom(new Atom(Element.Carbon));
            }

            return formula;
        }

        public Formula AddStructure(Formula structure, Bond.BondType bondType = Bond.BondType.Single)
        {
            AddAtom(structure._startAtom, bondType);
            foreach (var (key, value) in structure.GetStructure())
            {
                foreach (var bond in value)
                {
                    AddAtom(key, bond.GetBondType());
                }
            }

            return this;
        }

        private Formula AddGroup(Formula group, bool isSideGroup = true,
            Bond.BondType bondType = Bond.BondType.Single)
        {
            AddGroupToStructure(_structure, _currentAtom, group, bondType);
            _sides.AddRange(group._sides);
            OnBondsChanged();
            if (!isSideGroup)
            {
                _currentAtom = group._currentAtom;
            }

            return this;
        }

        /// <summary>
        /// Bond two atoms that are already in the formula, which closes a ring.
        /// </summary>
        public Formula AddBond(Atom first, Atom second, Bond.BondType bondType = Bond.BondType.Single)
        {
            if (_structure[first].Any(bond => bond.GetDestinationAtom() == second))
                throw new Exception("The atoms are already bonded");

            FormulaHelper.AddBondToStructure(first, second, _structure, bondType);
            OnBondsChanged();
            return this;
        }

        public Formula AddAtom(Atom newAtom, Bond.BondType bondType = Bond.BondType.Single, bool move = true)
        {
            //Note: Check current state of the current top atom
            var currentAtomData = CheckAtomData(_currentAtom);
            if (currentAtomData.AvailableConnectivity <= 0)
            {
                throw new Exception("Atom has no available connectivity");
            }

            FormulaHelper.AddAtomToStructure(_currentAtom, newAtom, _structure, bondType);
            OnBondsChanged();
            if (move)
            {
                _currentAtom = newAtom;
            }

            return this;
        }

        public Formula AddAllHydrogens()
        {
            Dictionary<Atom, List<Bond>> newStructure = new(_structure);

            foreach (var atom in _structure.Keys)
            {
                double totalBonds = FormulaHelper.GetTotalConnections(atom, _structure[atom]);
                var t = GetValencyToFill(atom, totalBonds) - totalBonds;
                if (!(t > 0.0D)) continue;

                for (var j = 0; j < t; j++)
                {
                    FormulaHelper.AddAtomToStructure(atom, new Atom(Element.Hydrogen), newStructure,
                        Bond.BondType.Single);
                }
            }

            _structure = newStructure;
            OnBondsChanged();
            return this;
        }

        /// <param name="atom"> The atom to add hydrogens to </param>
        /// <param name="totalBonds"> Its bonds, with one less for each positive charge and one more for each negative one </param>
        private static double GetValencyToFill(Atom atom, double totalBonds)
        {
            if (!FormulaHelper.HasImplicitHydrogens(atom)) return totalBonds;

            //Note: the valence of 0 of oxygen is only for the oxide ion, which already has two negative charges
            if (atom.GetElement() == Element.Oxygen && totalBonds <= 0.0D) return 2.0D;

            //Note: boron has an empty place, so a negative charge gives it one more bond instead of one less
            if (atom.GetElement() == Element.Boron) return 3.0D - 2.0D * atom.FormalCharge;

            //Note: the valence of 2 of carbon is only for carbon monoxide, hydrogens always complete it to 4.
            //A carbocation keeps the lower valence, as it has only three bonds.
            if (atom.GetElement() == Element.Carbon && atom.FormalCharge <= 0.0F) return 4.0D;

            return ElementProperty.GetElementProperty(atom.GetElement()).GetNextLowestValency(totalBonds);
        }

        public Formula MoveToAtom(Atom atom)
        {
            _currentAtom = atom;
            return this;
        }

        public Dictionary<Atom, List<Bond>> CloneStructure()
        {
            return FormulaHelper.ShallowCopyStructure(_structure);
        }

        public IReadOnlyDictionary<Atom, IReadOnlyList<Bond>> GetStructure()
        {
            var result = new Dictionary<Atom, IReadOnlyList<Bond>>();
            foreach (var (key, value) in _structure)
            {
                result[key] = new ReadOnlyCollection<Bond>(value);
            }

            return new ReadOnlyDictionary<Atom, IReadOnlyList<Bond>>(result);
        }

        public IReadOnlyList<Ring> GetRings()
        {
            return _rings ??= RingFinder.Find(_structure);
        }

        public IReadOnlyList<IReadOnlyList<Atom>> GetParts()
        {
            return _parts ??= PartFinder.Find(_structure);
        }

        public Atom GetStartAtom()
        {
            return _startAtom;
        }

        public IReadOnlyList<Atom> GetAtoms()
        {
            return _structure.Keys.ToList();
        }

        public IReadOnlyList<Bond> GetBonds()
        {
            return _structure.Values.SelectMany(bonds => bonds).ToList();
        }

        public IReadOnlyList<Bond> GetAtomBonds(Atom atom)
        {
            return _structure[atom];
        }

        public FormulaAtomData CheckAtomData(Atom atom)
        {
            var element = atom.GetElement();
            var isCarbon = element == Element.Carbon;
            var hydrogenCount = isCarbon ? 4 - _structure[atom].Count : 0;
            var availableConnectivity = float.MaxValue;
            var neighbors = new List<Atom>();
            var isInFormula = _structure.ContainsKey(atom);

            if (!isInFormula)
                return new FormulaAtomData(element, false, false, isCarbon, hydrogenCount,
                    availableConnectivity, neighbors);

            var inRing = GetRings().Any(ring => ring.Atoms.Contains(atom));
            availableConnectivity = (float)FormulaHelper.GetAvailableConnections(atom, _structure[atom]);
            neighbors = _structure[atom].Select(bond => bond.GetDestinationAtom()).ToList();

            return new FormulaAtomData(element, true, inRing, isCarbon, hydrogenCount,
                availableConnectivity, neighbors);
        }

        public void RemoveBond(Atom atom1, Atom atom2)
        {
            RemoveHalfBond(atom1, atom2);
            RemoveHalfBond(atom2, atom1);
            OnBondsChanged();
        }

        private void OnBondsChanged()
        {
            _rings = null;
            _parts = null;
            _optimumFrownsCode = null;
        }

        private void RemoveHalfBond(Atom source, Atom destination)
        {
            _structure[source].RemoveAll(bond => bond.GetDestinationAtom() == destination);
            if (_structure[source].Count == 0) _structure.Remove(source);
        }

        private static void AddGroupToStructure(Dictionary<Atom, List<Bond>> structureToMutate, Atom rootAtom,
            Formula group, Bond.BondType bondType)
        {
            foreach (var entry in group._structure)
            {
                if (structureToMutate.ContainsKey(entry.Key))
                {
                    throw new Exception("Cannot add a derivative of a Formula to itself.");
                }

                structureToMutate.Add(entry.Key, entry.Value);
            }

            FormulaHelper.AddBondToStructure(rootAtom, group._startAtom, structureToMutate, bondType);
        }

        /// <summary>
        /// A copy of this formula where a group takes the place of a hydrogen.
        /// </summary>
        /// <param name="hydrogen"> The hydrogen that is replaced </param>
        /// <param name="group"> The group, which starts with a hydrogen that leaves too </param>
        public Formula ReplaceHydrogen(Atom hydrogen, Formula group)
        {
            var root = _structure[hydrogen][0].GetDestinationAtom();
            var result = (Formula)Clone();
            result.RemoveBond(root, hydrogen);
            if (result._startAtom == hydrogen) result._startAtom = root;
            if (result._currentAtom == hydrogen) result._currentAtom = root;

            var groupHydrogen = group._startAtom;
            var groupRoot = group._structure[groupHydrogen][0].GetDestinationAtom();
            foreach (var (atom, bonds) in group._structure)
            {
                if (atom == groupHydrogen) continue;
                result._structure.Add(atom, bonds.Where(bond => bond.GetDestinationAtom() != groupHydrogen).ToList());
            }

            FormulaHelper.AddBondToStructure(root, groupRoot, result._structure, Bond.BondType.Single);
            result._sides.AddRange(group._sides);
            result.OnBondsChanged();
            return result;
        }

        /// <summary>
        /// A formula with several parts that are not bonded, made of copies of these formulas.
        /// </summary>
        public static Formula CreateSeparate(IEnumerable<Formula> parts)
        {
            Formula formula = null;
            foreach (var part in parts)
            {
                //Note: read again to have other atoms, as the same part can be there several times
                var copy = Deserialize(part.Serialize());
                if (formula == null) formula = copy;
                else formula.AddPart(copy);
            }

            return formula;
        }

        /// <summary>
        /// Each part as its own formula.
        /// </summary>
        public List<Formula> SplitParts()
        {
            return GetParts().Select(part =>
            {
                var formula = new Formula(part.ToDictionary(atom => atom, atom => _structure[atom]), part[0]);
                formula._sides.AddRange(_sides);
                return formula;
            }).ToList();
        }

        private void AddPart(Formula part)
        {
            foreach (var (atom, bonds) in part._structure) _structure.Add(atom, bonds);
            _sides.AddRange(part._sides);
            OnBondsChanged();
        }

        public static Formula JoinFormulae(Formula formula1, Formula formula2, Bond.BondType bondType) {
            formula2._startAtom = formula2._currentAtom;
            formula1.AddGroup(formula2, true, bondType);
            return (Formula)formula1.Clone();
        }
    }
}
