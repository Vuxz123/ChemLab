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

        // <-- mutate by adding structure to the formula -->
        private FormulaRing _rings;
        // <-- end -->

        public bool IsAromatic => _rings is { IsAromatic: true };
        public bool IsCyclic => _rings != null;

        private Atom _currentAtom;
        private string _optimumFrownsCode;

        private Formula()
        {
            _startAtom = null;
            _structure = new Dictionary<Atom, List<Bond>>();
            _rings = null;
        }

        private Formula(Atom startAtom)
        {
            _startAtom = startAtom;
            _structure = new Dictionary<Atom, List<Bond>>();
            _rings = null;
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

            formula._rings = _rings?.CloneRing(formula);
            formula._startAtom = _startAtom;
            formula._currentAtom = _currentAtom;
            formula._optimumFrownsCode = null;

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

        public static FormulaRing CreateNewRingCarbonFormula(int size)
        {
            if (size < 3)
            {
                throw new Exception("Ring size must be greater than 2");
            }

            var formula = CreateNewFormula(new Atom(Element.Carbon));
            var ring = new FormulaRing(size, formula);
            formula._rings = ring;
            return ring;
        }

        public Formula AddAtom(Atom newAtom, Bond.BondType bondType = Bond.BondType.Single, bool move = true)
        {
            var currentAtomData = CheckAtomData(_currentAtom);
            if (currentAtomData.InRing)
            {
                throw new Exception("Cannot modify Atoms in cycle, use GetRings().AddBranch() instead");
            }
            
            return AddAtomI(newAtom, bondType, move);
        }

        public Formula AddStructure(Formula structure, Bond.BondType bondType = Bond.BondType.Single)
        {
            if (_rings != null && structure.IsCyclic)
                throw new Exception("Cannot add cyclic structure to cyclic formula");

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
            var currentAtomData = CheckAtomData(_currentAtom);
            if (currentAtomData.InRing)
            {
                throw new Exception("Cannot modify Atoms in cycle, use GetRings().AddBranch() instead");
            }
            
            AddGroupToStructure(_structure, _currentAtom, group, bondType);
            if (!isSideGroup)
            {
                _currentAtom = group._currentAtom;
            }

            return this;
        }

        private Formula AddGroupToPosition(Formula group, int position, Bond.BondType bondType = Bond.BondType.Single)
        {
            AddGroupToStructure(_structure, _rings.RingAtoms[position], group, bondType);
            _rings.Branches.Add((position, group._startAtom));
            _currentAtom = group._currentAtom;
            return this;
        }

        private Formula AddAtomI(Atom newAtom, Bond.BondType bondType = Bond.BondType.Single, bool move = true)
        {
            //Note: Check current state of the current top atom
            var currentAtomData = CheckAtomData(_currentAtom);
            if (currentAtomData.AvailableConnectivity <= 0)
            {
                throw new Exception("Atom has no available connectivity");
            }

            FormulaHelper.AddAtomToStructure(_currentAtom, newAtom, _structure, bondType);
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

                var atomData = CheckAtomData(atom);

                if (atomData.InRing)
                {
                    var position = _rings.RingAtoms.IndexOf(atom);
                    for (var j = 0; j < t; j++)
                    {
                        _rings.AddBranch(position, new Atom(Element.Hydrogen));
                    }
                }
                else
                {
                    for (var j = 0; j < t; j++)
                    {
                        FormulaHelper.AddAtomToStructure(atom, new Atom(Element.Hydrogen), newStructure,
                            Bond.BondType.Single);
                    }
                }
            }

            _structure = newStructure;
            return this;
        }

        private static double GetValencyToFill(Atom atom, double totalBonds)
        {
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

        public IFormulaRing GetRings()
        {
            return _rings;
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

            var inRing = _rings != null && _rings.RingAtoms.Contains(atom);
            availableConnectivity = (float)FormulaHelper.GetAvailableConnections(atom, _structure[atom]);
            neighbors = _structure[atom].Select(bond => bond.GetDestinationAtom()).ToList();

            return new FormulaAtomData(element, true, inRing, isCarbon, hydrogenCount,
                availableConnectivity, neighbors);
        }

        public void RemoveBond(Atom atom1, Atom atom2)
        {
            var atom1Data = CheckAtomData(atom1);
            var atom2Data = CheckAtomData(atom2);
            switch (atom1Data.InRing)
            {
                case false when !atom2Data.InRing:
                {
                    var bond = _structure[atom1].First(b => b.GetDestinationAtom() == atom2);
                    RemoveBondNonCheckRing(bond);

                    var stack = new Stack<Atom>();

                    stack.Push(bond.GetDestinationAtom());

                    while (stack.TryPop(out var temp))
                    {
                        foreach (var neighbor in _structure[temp]
                                     .Where(neighbor => neighbor.GetDestinationAtom() == atom1))
                        {
                            RemoveBondNonCheckRing(neighbor);
                            stack.Push(neighbor.GetSourceAtom());
                        }
                    }

                    break;
                }
                case true when atom2Data.InRing:
                {
                    _rings.RemoveBond(atom1, atom2);

                    break;
                }
            }
        }

        private void RemoveBondNonCheckRing(Bond bond)
        {
            var sourceAtom = bond.GetSourceAtom();
            var destinationAtom = bond.GetDestinationAtom();
            _structure[sourceAtom].Remove(bond);
            _structure[destinationAtom].Remove(bond);
            if (_structure[sourceAtom].Count == 0)
            {
                _structure.Remove(sourceAtom);
            }

            if (_structure[destinationAtom].Count == 0)
            {
                _structure.Remove(destinationAtom);
            }
        }

        private static void AddGroupToStructure(Dictionary<Atom, List<Bond>> structureToMutate, Atom rootAtom,
            Formula group, Bond.BondType bondType)
        {
            if (group.IsCyclic)
            {
                throw new Exception(
                    "Cannot add Cycles as side-groups - to create a Cyclic Molecule, start with the Cycle and use addGroupAtPosition(), or use Formula.joinFormulae if this is in a Generic Reaction");
            }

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

        public static Formula JoinFormulae(Formula formula1, Formula formula2, Bond.BondType bondType) {
            Formula formula;
            if (formula2.IsCyclic) {
                if (formula1.IsCyclic) {
                    throw new FormulaModificationException(formula1, "Cannot join two cyclic structures.");
                }

                formula1._startAtom = formula1._currentAtom;
                formula2.AddGroup(formula1, false, bondType);
                formula = formula2;
            } else {
                formula2._startAtom = formula2._currentAtom;
                formula1.AddGroup(formula2, true, bondType);
                formula = formula1;
            }

            return (Formula)formula.Clone();
        }
    }
}
