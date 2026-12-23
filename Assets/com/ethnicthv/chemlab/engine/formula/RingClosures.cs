using System;
using System.Collections.Generic;
using com.ethnicthv.chemlab.engine.api;
using com.ethnicthv.chemlab.engine.api.atom;

namespace com.ethnicthv.chemlab.engine.formula
{
    /// <summary>
    /// The ring numbers read in a formula: two atoms with the same number are bonded. A number can be used again after.
    /// The letters of the double bonds are kept here too, as they need all of the atoms.
    /// </summary>
    internal class RingClosures
    {
        private readonly Dictionary<char, (Atom Atom, Bond.BondType? BondType)> _openRings = new();
        private readonly List<(Atom, Atom, Bond.BondType)> _bonds = new();

        /// <summary> See <see cref="Formula.FindSides"/> </summary>
        public readonly List<(Atom First, Atom Second, char Side)> Sides = new();

        /// <param name="number"> The number after the atom </param>
        /// <param name="atom"> The atom </param>
        /// <param name="bondType"> The bond written before the number, null if there is none </param>
        public void Add(char number, Atom atom, Bond.BondType? bondType)
        {
            if (!_openRings.Remove(number, out var start))
            {
                _openRings.Add(number, (atom, bondType));
                return;
            }

            if (start.Atom == atom) throw new Exception("Ring " + number + " bonds an atom to itself");
            if (start.BondType.HasValue && bondType.HasValue && start.BondType != bondType)
                throw new Exception("Ring " + number + " has two kinds of bond");

            _bonds.Add((start.Atom, atom, start.BondType ?? bondType ?? Bond.BondType.Single));
        }

        public void AddBondsTo(Formula formula)
        {
            foreach (var number in _openRings.Keys)
            {
                throw new Exception("Ring " + number + " is never closed");
            }

            foreach (var (first, second, bondType) in _bonds)
            {
                formula.AddBond(first, second, bondType);
            }
        }
    }
}
