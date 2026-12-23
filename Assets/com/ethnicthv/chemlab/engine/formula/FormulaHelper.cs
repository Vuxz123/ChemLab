using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using com.ethnicthv.chemlab.engine.api;
using com.ethnicthv.chemlab.engine.api.atom;
using com.ethnicthv.chemlab.engine.api.element;
using com.ethnicthv.chemlab.engine.serializer;
using UnityEngine;

namespace com.ethnicthv.chemlab.engine.formula
{
    public abstract class FormulaHelper
    {
        public static void AddAtomToStructure(Atom rootAtom, Atom addedAtom, Dictionary<Atom, List<Bond>> mutableStructure, Bond.BondType bondType)
        {
            if (!mutableStructure.ContainsKey(rootAtom))
            {
                mutableStructure[rootAtom] = new List<Bond>();
            }
            mutableStructure.Add(addedAtom, new List<Bond>());
            mutableStructure[rootAtom].Add(new Bond(rootAtom, addedAtom, bondType));
            mutableStructure[addedAtom].Add(new Bond(addedAtom, rootAtom, bondType));
        }
        
        public static void AddBondToStructure(Atom srcAtom, Atom dstAtom, Dictionary<Atom, List<Bond>> mutableStructure, Bond.BondType bondType)
        {
            if (!mutableStructure.ContainsKey(srcAtom))
            {
                mutableStructure[srcAtom] = new List<Bond>();
            }
            if (!mutableStructure.ContainsKey(dstAtom))
            {
                mutableStructure[dstAtom] = new List<Bond>();
            }
            mutableStructure[srcAtom].Add(new Bond(srcAtom, dstAtom, bondType));
            mutableStructure[dstAtom].Add(new Bond(dstAtom, srcAtom, bondType));
        }
        
        public static double GetAvailableConnections(Atom atom, IReadOnlyList<Bond> bonds)
        {
            var connections = atom.GetMaxConnectivity();
            connections = bonds.Aggregate(connections, (current, bond) => current -
                                                                          (bond.GetBondType() == Bond.BondType.Aromatic
                                                                              ? 1.5f
                                                                              : (float) bond.GetBondType()));
            connections += atom.FormalCharge;
            if (atom.HasSingleElectron) connections--;
            return connections;
        }

        /// <summary>
        /// Whether the hydrogens of an atom can be left out of a code. Those of metals are always written.
        /// </summary>
        public static bool HasImplicitHydrogens(Atom atom)
        {
            if (atom.GetElement() == Element.Hydrogen) return atom.FormalCharge == 0;
            return atom.GetProperty().Group != ElementGroup.Metals;
        }

        public static double GetTotalConnections(Atom atom, IReadOnlyList<Bond> bonds)
        {
            return atom.GetMaxConnectivity() - GetAvailableConnections(atom, bonds);
        }
        
        public static Dictionary<Atom, List<Bond>> ShallowCopyStructure(Dictionary<Atom, List<Bond>> structureToCopy)
        {
            Dictionary<Atom, List<Bond>> newStructure = new();
            foreach (var atom in structureToCopy.Keys)
            {
                var oldBonds = structureToCopy[atom];
                var newBonds = oldBonds.Select(oldBond =>
                    new Bond(atom, oldBond.GetDestinationAtom(), oldBond.GetBondType())).ToList();

                newStructure[atom] = newBonds;
            }

            return newStructure;
        }

        public static Dictionary<Atom, List<Bond>> StripHydrogens(Dictionary<Atom, List<Bond>> structure)
        {
            Dictionary<Atom, List<Bond>> newStructure = new();
            foreach (var (atom, value) in structure)
            {
                var bondsToInclude = new List<Bond>();
                var includeAtom = !atom.IsNeutralHydrogen();
                foreach (var bond in value) {
                    if (WritesHydrogens(atom) || WritesHydrogens(bond.GetDestinationAtom()) || !bond.GetDestinationAtom().IsNeutralHydrogen()) {
                        bondsToInclude.Add(bond);
                        if (WritesHydrogens(bond.GetDestinationAtom())) includeAtom = true;
                    }
                }

                if (includeAtom)
                {
                    newStructure[atom] = bondsToInclude;
                }
            }
            return newStructure;
        }

        private static bool WritesHydrogens(Atom atom)
        {
            return atom.FormalCharge != 0 || !HasImplicitHydrogens(atom);
        }

        public static Bond.BondType TrailingBondType(string symbol)
        {
            return BondSerialize.Deserialize(symbol[^1]);
        }
    }
}