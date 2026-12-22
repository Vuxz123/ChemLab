using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.api;
using com.ethnicthv.chemlab.engine.api.atom;
using com.ethnicthv.chemlab.engine.api.element;
using com.ethnicthv.chemlab.engine.api.molecule.formula;

namespace com.ethnicthv.chemlab.engine.formula
{
    public partial class Formula
    {
        public class FormulaRing : IFormulaRing
        {
            public string Topology { get; private set; }
            public int MaxConnections { get; private set; }
            public readonly int Size;
            public Atom StartAtom => RingAtoms[0];
            public bool IsAromatic { get; private set; }
            
            private readonly Formula _formula;

            public bool IsUnstable => _numOfDoubleBond is 3 or 4 or > 8;

            internal readonly List<Atom> RingAtoms;
            internal readonly List<(int, Atom)> Branches;

            private int _numOfDoubleBond;
            private bool _isFormed;
            
            public FormulaRing CloneRing(Formula formula)
            {
                var ring = new FormulaRing(Size, formula);
                ring.RingAtoms.AddRange(RingAtoms);
                ring.Branches.AddRange(Branches);
                ring._numOfDoubleBond = _numOfDoubleBond;
                ring._isFormed = _isFormed;
                ring.Topology = Topology;
                ring.MaxConnections = MaxConnections;
                ring.IsAromatic = IsAromatic;
                return ring;
            }

            public FormulaRing(int size, Formula formula)
            {
                if (size < 3)
                {
                    throw new Exception("Ring size must be greater than 2");
                }

                Size = size;
                _formula = formula;
                RingAtoms = new List<Atom>(size);
                Branches = new List<(int, Atom)>();
            }

            public FormulaRing SetAtom(Atom atom, Bond.BondType bondType = Bond.BondType.Single)
            {
                if (bondType == Bond.BondType.Triple) throw new Exception("Cannot set triple bond for ring atom");

                _formula.AddAtomI(atom, bondType);
                RingAtoms.Add(atom);

                if (bondType == Bond.BondType.Double)
                {
                    _numOfDoubleBond++;
                }

                return this;
            }

            private FormulaRing AddBranchC(int position, Atom sideBranch, Bond.BondType bondType = Bond.BondType.Single)
            {
                if (position < 0 || position >= Size)
                {
                    throw new Exception("Branch position is out of range");
                }

                // Note: add sideBranch to formula
                _formula.MoveToAtom(RingAtoms[position]);
                _formula.AddAtomI(sideBranch, bondType);

                Branches.Add((position, sideBranch));

                return this;
            }

            private FormulaRing AddBranchC(int position, Formula sideBranch,
                Bond.BondType bondType = Bond.BondType.Single)
            {
                if (position < 0 || position >= Size)
                {
                    throw new Exception("Branch position is out of range");
                }

                // Note: add sideBranch to formula
                _formula.MoveToAtom(RingAtoms[position]);
                _formula.AddStructure(sideBranch, bondType);

                Branches.Add((position, sideBranch._startAtom));

                return this;
            }

            /// <summary>
            /// A method to form the ring.
            /// This method will create a ring for the formula.
            /// </summary>
            /// <param name="nextCurrentAtomIndex">
            /// The index of the next atom for the builder to continue building the formula.
            /// </param>
            /// <param name="bondType">
            /// The bond type between the start atom and the end atom.
            /// </param>
            /// <returns>
            /// The formula with the formed ring.
            /// </returns>
            /// <exception cref="Exception">
            /// Throw an exception if the ring is already formed or the ring size is not match with the ring structure.
            /// </exception>
            public Formula FormRing(int nextCurrentAtomIndex, string topology,
                Bond.BondType bondType = Bond.BondType.Single)
            {
                if (_isFormed)
                {
                    throw new Exception("Ring is already formed");
                }

                if (Size != RingAtoms.Count)
                {
                    throw new Exception("Ring size is not match with ring structure");
                }

                // Note: set bond between start atom and end atom
                FormulaHelper.AddBondToStructure(StartAtom, _formula._currentAtom, _formula._structure, bondType);
                if (bondType == Bond.BondType.Double)
                {
                    _numOfDoubleBond++;
                }

                // Note: check if ring is aromatic
                if (RingAtoms.Count == 6 && _numOfDoubleBond == 3)
                {
                    var tempBool = 0;
                    for (var i = 0; i < RingAtoms.Count; i++)
                    {
                        if (RingAtoms[i].GetElement() != Element.Carbon)
                        {
                            IsAromatic = false;
                            break;
                        }

                        var bond = _formula.GetAtomBonds(RingAtoms[i])
                            .First(b => b.GetDestinationAtom() == RingAtoms[(i + 1) % 6]);

                        switch (bond.GetBondType())
                        {
                            case Bond.BondType.Single:
                                if (tempBool == 1)
                                {
                                    IsAromatic = false;
                                    break;
                                }

                                tempBool = -1;
                                break;
                            case Bond.BondType.Double:
                                if (tempBool == 1)
                                {
                                    IsAromatic = false;
                                    break;
                                }

                                tempBool = 1;
                                break;
                            case Bond.BondType.Aromatic:
                            case Bond.BondType.Triple:
                            default:
                                IsAromatic = false;
                                break;
                        }

                        if (IsAromatic == false)
                        {
                            break;
                        }
                    }
                }

                var c = RingAtoms.Sum(atom => FormulaHelper.GetAvailableConnections(atom, _formula.GetAtomBonds(atom)));

                // Note: update current atom
                _formula._currentAtom = RingAtoms[nextCurrentAtomIndex];
                _isFormed = true;

                Topology = topology;
                MaxConnections = (int)c;

                return _formula;
            }

            public void RemoveBond(Atom atom1, Atom atom2)
            {
                if (!RingAtoms.Contains(atom1) || !RingAtoms.Contains(atom2)) return;

                _formula.RemoveBondNonCheckRing(
                    _formula.GetAtomBonds(atom1).First((b) => b.GetDestinationAtom() == atom2));
                _formula._rings = null;
            }

            public IReadOnlyList<Atom> GetRingAtoms()
            {
                return RingAtoms;
            }

            public IReadOnlyList<(int, Atom)> GetBranches()
            {
                return Branches;
            }

            public void AddBranch(int position, Atom sideBranch,
                Bond.BondType bondType = Bond.BondType.Single)
            {
                AddBranchC(position, sideBranch, bondType);
            }

            public void AddBranch(int position, IFormula sideBranch, Bond.BondType bondType = Bond.BondType.Single)
            {
                if (sideBranch is Formula formula)
                {
                    AddBranchC(position, formula, bondType);
                }
                else
                {
                    throw new Exception("Cannot add non-formula side branch");
                }
            }

            public FormulaAtomData CheckAtomData(Atom atom)
            {
                return _formula.CheckAtomData(atom);
            }

            public int GetConnections()
            {
                return MaxConnections;
            }
        }
    }
}
