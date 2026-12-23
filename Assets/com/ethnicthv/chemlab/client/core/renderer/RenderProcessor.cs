using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.client.model;
using com.ethnicthv.chemlab.client.model.bond;
using com.ethnicthv.chemlab.client.model.crystal;
using com.ethnicthv.chemlab.client.model.position;
using com.ethnicthv.chemlab.client.model.position.topology.rings;
using com.ethnicthv.chemlab.engine.api;
using com.ethnicthv.chemlab.engine.api.atom;
using com.ethnicthv.chemlab.engine.api.element;
using com.ethnicthv.chemlab.engine.api.molecule.formula;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.core.renderer
{
    public class RenderProcessor
    {
        private readonly LinkedList<(IFormula, Vector3)> _storageFormulas = new();

        private readonly Dictionary<Element, List<GenericAtomModel>> _atoms = new();
        private readonly List<SingleBondModel> _1Bonds = new();
        private readonly List<DoubleBondModel> _2Bonds = new();
        private readonly List<TripleBondModel> _3Bonds = new();
        private readonly List<SharedBondModel> _sharedBonds = new();
        private readonly List<(Vector3, Vector3)> _bondLines = new();
        private readonly List<ChargeLabel> _chargeLabels = new();
        
        private readonly List<(Vector3, Vector3)> _bounds = new();
        
        private int _atomCount = 0;
        
        public IReadOnlyDictionary<Element, List<GenericAtomModel>> Atoms => _atoms;
        public IReadOnlyList<SingleBondModel> SingleBonds => _1Bonds;
        public IReadOnlyList<DoubleBondModel> DoubleBonds => _2Bonds;
        public IReadOnlyList<TripleBondModel> TripleBonds => _3Bonds;

        /// <summary> Bonds between a single and a double one, because the double bond could be at any of them </summary>
        public IReadOnlyList<SharedBondModel> SharedBonds => _sharedBonds;
        /// <summary> The two ends of every bond </summary>
        public IReadOnlyList<(Vector3, Vector3)> BondLines => _bondLines;
        public IReadOnlyList<ChargeLabel> ChargeLabels => _chargeLabels;

        public void AddFormula(IFormula formula, Vector3 offset)
        {
            _storageFormulas.AddLast((formula, offset));
            Refresh();
        }

        public void RemoveFormula(IFormula formula)
        {
            var node = _storageFormulas.First;
            while (node != null)
            {
                if (node.Value.Item1 == formula)
                {
                    _storageFormulas.Remove(node);
                    break;
                }

                node = node.Next;
            }

            Refresh();
        }

        public void Clear()
        {
            _storageFormulas.Clear();
        }

        public void Refresh()
        {
            _atoms.Clear();
            _1Bonds.Clear();
            _2Bonds.Clear();
            _3Bonds.Clear();
            _sharedBonds.Clear();
            _bondLines.Clear();
            _chargeLabels.Clear();
            _bounds.Clear();
        }
        
        public bool HasAnyRenderEntity()
        {
            return _storageFormulas.Count > 0;
        }

        public (Vector3, Vector3) GetBound(int index)
        {
            if (index < 0 || index >= _bounds.Count) return (Vector3.zero, Vector3.zero);
            return _bounds[index];
        }

        public void Recalculate()
        {
            _atomCount = 0;
            var overallLowest = Vector3.positiveInfinity;
            var overallHighest = Vector3.negativeInfinity;
            foreach (var temp in _storageFormulas)
            {
                var (formula, offset) = temp;
                var ringLayout = new RingLayout(formula);
                var calculator = new PositionCalculator(formula);

                var lowest = Vector3.positiveInfinity;
                var highest = Vector3.negativeInfinity;

                #region Atom position calculation

                var parts = formula.GetParts()
                    .Select(part => PlacePart(formula, part, offset, ringLayout, calculator)).ToList();
                if (CrystalBlock.IsFor(formula)) parts = CrystalBlock.Create(parts, offset);

                foreach (var model in parts.SelectMany(part => part))
                {
                    if (!_atoms.TryGetValue(model.GetAtom().GetElement(), out var sameElement))
                    {
                        sameElement = new List<GenericAtomModel>();
                        _atoms.Add(model.GetAtom().GetElement(), sameElement);
                    }

                    sameElement.Add(model);
                    _atomCount++;
                    lowest = Vector3.Min(lowest, model.Position);
                    highest = Vector3.Max(highest, model.Position);
                }

                _bounds.Add((lowest, highest));

                #endregion

                #region Overall bounds
                
                if (lowest.x < overallLowest.x) overallLowest.x = lowest.x;
                if (lowest.y < overallLowest.y) overallLowest.y = lowest.y;
                if (lowest.z < overallLowest.z) overallLowest.z = lowest.z;
                
                if (highest.x > overallHighest.x) overallHighest.x = highest.x;
                if (highest.y > overallHighest.y) overallHighest.y = highest.y;
                if (highest.z > overallHighest.z) overallHighest.z = highest.z;

                #endregion

                var sharedBonds = new SharedBonds(formula);

                //Note: a crystal has many copies of an ion, but shows the charge only at the first one
                var labeled = parts.SelectMany(part => part).GroupBy(model => model.GetAtom())
                    .ToDictionary(copies => copies.Key, copies => copies.First());
                _chargeLabels.AddRange(ChargeLabel.Find(formula, sharedBonds, labeled));

                foreach (var part in parts) AddBonds(formula, part, sharedBonds);
            }
        }

        private void AddBonds(IFormula formula, List<GenericAtomModel> part, SharedBonds sharedBonds)
        {
            var models = part.ToDictionary(model => model.GetAtom());
            var done = new HashSet<Atom>();
            var aromaticRings = formula.GetRings()
                .Where(ring => ring.IsAromatic && models.ContainsKey(ring.Atoms[0])).ToList();
            foreach (var model in part)
            {
                foreach (var bond in formula.GetAtomBonds(model.GetAtom()))
                {
                    //Note: the other atom has the same bond
                    if (done.Contains(bond.GetDestinationAtom())) continue;

                    var destModel = models[bond.GetDestinationAtom()];
                    var dirVec = destModel.Position - model.Position;
                    var rotation = Quaternion.FromToRotation(Vector3.up, dirVec);
                    var length = dirVec.magnitude;
                    _bondLines.Add((model.Position, destModel.Position));

                    var ring = aromaticRings.Find(aromatic => aromatic.Atoms.Contains(model.GetAtom()) &&
                                                              aromatic.Atoms.Contains(destModel.GetAtom()));
                    if (ring != null)
                    {
                        //Note: the dashed line is inside the ring
                        var center = ring.Atoms.Aggregate(Vector3.zero, (sum, atom) => sum + models[atom].Position) /
                                     ring.Atoms.Count;
                        var inside = Vector3.ProjectOnPlane(center - model.Position, dirVec);
                        rotation = Quaternion.LookRotation(Vector3.Cross(inside, dirVec), dirVec);
                        _sharedBonds.Add(new SharedBondModel(model.Position, rotation, length));
                        continue;
                    }

                    if (sharedBonds.Contains(bond))
                    {
                        _sharedBonds.Add(new SharedBondModel(model.Position, rotation, length));
                        continue;
                    }

                    switch (bond.GetBondType())
                    {
                        case Bond.BondType.Single:
                            _1Bonds.Add(new SingleBondModel(model.Position, rotation, length));
                            break;
                        case Bond.BondType.Double:
                        case Bond.BondType.Aromatic:
                            _2Bonds.Add(new DoubleBondModel(model.Position, rotation, length));
                            break;
                        case Bond.BondType.Triple:
                            _3Bonds.Add(new TripleBondModel(model.Position, rotation, length));
                            break;
                        default:
                            throw new ArgumentOutOfRangeException();
                    }
                }

                done.Add(model.GetAtom());
            }
        }

        private List<GenericAtomModel> PlacePart(IFormula formula, IReadOnlyList<Atom> part, Vector3 position,
            RingLayout ringLayout, PositionCalculator calculator)
        {
            var models = new List<GenericAtomModel>();
            var placed = new Dictionary<Atom, Vector3>();
            var atomsVisited = new HashSet<Atom>();
            var atomsQueue = new Queue<(Atom, GenericAtomModel)>();

            //Note: a ring has a fixed place, so the other atoms are placed around it
            var startAtom = formula.GetRings().Select(ring => ring.Atoms[0]).FirstOrDefault(part.Contains) ??
                            (part.Contains(formula.GetStartAtom()) ? formula.GetStartAtom() : part[0]);
            atomsQueue.Enqueue((startAtom, null));

            while (atomsQueue.TryDequeue(out var value))
            {
                var (atom, prevAtomModel) = value;
                if (!atomsVisited.Add(atom)) continue;

                var atomModel = new GenericAtomModel(atom)
                {
                    ParentAtom = prevAtomModel
                };
                models.Add(atomModel);

                foreach (var bond in formula.GetAtomBonds(atom))
                {
                    if (atomsVisited.Contains(bond.GetDestinationAtom())) continue;

                    atomsQueue.Enqueue((bond.GetDestinationAtom(), atomModel));
                }

                //Note: the first atom has no direction, and the ones around a ring are placed with it
                if (prevAtomModel == null)
                {
                    atomModel.Position = position;
                }
                else if (!placed.TryGetValue(atom, out atomModel.Position))
                {
                    atomModel.Position = calculator.GetPosition(atom, prevAtomModel, placed);
                }

                placed[atom] = atomModel.Position;
                if (ringLayout.NeedsPlace(atom)) ringLayout.Place(atom, prevAtomModel, placed);
            }

            return models;
        }

        public int GetAtomCount()
        {
            return _atomCount;
        }
    }
}