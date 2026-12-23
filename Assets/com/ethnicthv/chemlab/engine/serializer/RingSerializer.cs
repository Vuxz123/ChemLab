using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using com.ethnicthv.chemlab.engine.api;
using com.ethnicthv.chemlab.engine.api.atom;
using com.ethnicthv.chemlab.engine.api.element;

namespace com.ethnicthv.chemlab.engine.serializer
{
    /// <summary>
    /// Writes a structure with any rings: every bond that closes a ring becomes a number after both of its atoms.
    /// </summary>
    public class RingSerializer
    {
        private readonly Dictionary<Atom, List<Bond>> _structure;
        private readonly Dictionary<Atom, List<Bond>> _nextBonds = new();
        private readonly Dictionary<Atom, List<Bond>> _closingBonds = new();
        private readonly Dictionary<(Atom, Atom), int> _openNumbers = new();
        private readonly IReadOnlyDictionary<(Atom, Atom), char> _letters;

        private RingSerializer(Dictionary<Atom, List<Bond>> structure, IReadOnlyDictionary<(Atom, Atom), char> letters)
        {
            _structure = structure;
            _letters = letters;
        }

        /// <param name="structure"> The atoms and bonds to write, in this order </param>
        /// <param name="letters"> What to write after some of the double bonds </param>
        public static string Serialize(Dictionary<Atom, List<Bond>> structure,
            IReadOnlyDictionary<(Atom, Atom), char> letters)
        {
            var serializer = new RingSerializer(structure, letters);
            var start = structure.Keys.First();
            serializer.SplitBonds(start, null);
            return serializer.Write(start);
        }

        private void SplitBonds(Atom atom, Atom previous)
        {
            _nextBonds.Add(atom, new List<Bond>());
            _closingBonds.Add(atom, new List<Bond>());
            foreach (var bond in _structure[atom])
            {
                var other = bond.GetDestinationAtom();
                if (other == previous) continue;

                if (!_nextBonds.ContainsKey(other))
                {
                    _nextBonds[atom].Add(bond);
                    SplitBonds(other, atom);
                }
                else if (_closingBonds[atom].All(closing => closing.GetDestinationAtom() != other))
                {
                    _closingBonds[atom].Add(bond);
                    _closingBonds[other].Add(new Bond(other, atom, bond.GetBondType()));
                }
            }
        }

        private string Write(Atom atom)
        {
            var text = ElementProperty.GetElementProperty(atom.GetElement()).Symbol;
            //Note: the first number of an R-Group is always its own
            if (atom.GetElement() == Element.RGroup) text += atom.RGroupNumber;
            text += WriteRingNumbers(atom) + (atom.HasSingleElectron ? "*" : "") + WriteCharge(atom);

            var nextBonds = _nextBonds[atom];
            if (nextBonds.Count == 0) return text;

            var chain = nextBonds[^1];
            text += WriteBond(chain);
            for (var i = 0; i < nextBonds.Count - 1; i++)
            {
                text += "(" + WriteBond(nextBonds[i]) +
                        Write(nextBonds[i].GetDestinationAtom()) + ")";
            }

            return text + Write(chain.GetDestinationAtom());
        }

        private string WriteBond(Bond bond)
        {
            var text = BondSerialize.Serialize(bond.GetBondType());
            return _letters.TryGetValue((bond.GetSourceAtom(), bond.GetDestinationAtom()), out var letter) ? text + letter : text;
        }

        private static string WriteCharge(Atom atom)
        {
            if (atom.FormalCharge == 0) return "";
            return "^" + atom.FormalCharge.ToString(atom.FormalCharge % 1 != 0 ? "G" : "F0", CultureInfo.InvariantCulture);
        }

        private string WriteRingNumbers(Atom atom)
        {
            var text = "";
            var closed = new List<(Atom, Atom)>();
            foreach (var bond in _closingBonds[atom])
            {
                var other = bond.GetDestinationAtom();
                if (_openNumbers.TryGetValue((other, atom), out var number))
                {
                    closed.Add((other, atom));
                    text += number;
                    continue;
                }

                number = Enumerable.Range(1, 9).FirstOrDefault(free => !_openNumbers.ContainsValue(free));
                if (number == 0) throw new Exception("More than 9 rings are open at the same time");
                _openNumbers.Add((atom, other), number);
                text += BondSerialize.Serialize(bond.GetBondType()) + number;
            }

            //Note: only free them now, so an atom never has the same number twice
            foreach (var bond in closed) _openNumbers.Remove(bond);
            return text;
        }
    }
}
