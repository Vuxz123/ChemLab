using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using com.ethnicthv.chemlab.engine.api;
using com.ethnicthv.chemlab.engine.api.atom;
using com.ethnicthv.chemlab.engine.api.element;
using com.ethnicthv.chemlab.engine.api.error.formula;
using com.ethnicthv.chemlab.engine.api.molecule.formula;
using com.ethnicthv.chemlab.engine.serializer;

namespace com.ethnicthv.chemlab.engine.formula
{
    public partial class Formula
    {
        /// <summary>
        /// The code of the molecule. It is made from the structure, so it does not depend on the code that was read.
        /// </summary>
        public string Serialize()
        {
            if (_optimumFrownsCode != null)
            {
                return _optimumFrownsCode;
            }

            _optimumFrownsCode = SerializeStructure();
            return _optimumFrownsCode;
        }

        private string SerializeStructure()
        {
            if (GetParts().Count > 1)
            {
                return "linear:" + string.Join(PartSeparator, GetParts()
                    .Select(part => (Charge: part.Sum(atom => atom.FormalCharge), Code: SerializePart(part)))
                    .OrderByDescending(part => part.Charge).ThenBy(part => part.Code, StringComparer.Ordinal)
                    .Select(part => part.Code));
            }

            if (GetRings().Count == 1 && IsBenzene(GetRings()[0]))
                return FormulaTopologies.Benzene + ":" + SerializeRingBranches(GetRings()[0].Atoms);

            return "linear:" + SerializePart(GetAtoms());
        }

        private string SerializePart(IReadOnlyList<Atom> atoms)
        {
            var part = atoms.ToDictionary(atom => atom, atom => _structure[atom]);
            var structure = FormulaHelper.StripHydrogens(part);
            //Note: hydrogen gas has nothing else to write
            return CanonicalSerializer.Serialize(structure.Count > 0 ? structure : part,
                GetRings().Where(ring => part.ContainsKey(ring.Atoms[0])).ToList(), GetSideLetters());
        }

        private static bool IsBenzene(Ring ring)
        {
            return ring.IsAromatic && ring.Atoms.Count == 6 &&
                   ring.Atoms.All(atom => atom.GetElement() == Element.Carbon && atom.FormalCharge == 0);
        }

        /// <summary>
        /// The branch of each position, without the empty ones at the end.
        /// The ring can be read from any position in both directions, so always the same reading is chosen.
        /// </summary>
        private string SerializeRingBranches(IReadOnlyList<Atom> ringAtoms)
        {
            var branches = ringAtoms.Select(atom => SerializeRingBranch(atom, ringAtoms)).ToArray();
            var best = branches;
            foreach (var direction in new[] { 1, -1 })
            {
                for (var start = 0; start < branches.Length; start++)
                {
                    var turned = branches.Select((_, i) =>
                        branches[(start + direction * i + branches.Length) % branches.Length]).ToArray();
                    if (IsReadBefore(turned, best)) best = turned;
                }
            }

            return string.Join(",", best).TrimEnd(',');
        }

        private static bool IsReadBefore(string[] first, string[] second)
        {
            for (var i = 0; i < first.Length; i++)
            {
                var order = string.CompareOrdinal(first[i], second[i]);
                if (order != 0) return order > 0;
            }

            return false;
        }

        private string SerializeRingBranch(Atom ringAtom, IReadOnlyList<Atom> ringAtoms)
        {
            var root = _structure[ringAtom].Select(bond => bond.GetDestinationAtom())
                .FirstOrDefault(atom => !ringAtoms.Contains(atom) && !atom.IsNeutralHydrogen());
            if (root == null) return "";

            var branch = new Dictionary<Atom, List<Bond>>();
            var atoms = new Stack<Atom>();
            atoms.Push(root);
            while (atoms.TryPop(out var atom))
            {
                if (branch.ContainsKey(atom)) continue;
                branch[atom] = _structure[atom].Where(bond => bond.GetDestinationAtom() != ringAtom).ToList();
                foreach (var bond in branch[atom]) atoms.Push(bond.GetDestinationAtom());
            }

            return CanonicalSerializer.Serialize(FormulaHelper.StripHydrogens(branch), Array.Empty<Ring>(), GetSideLetters(), root);
        }

        private const string PartSeparator = ".";

        // A dot can also be in a charge, but there is always a digit after it
        private static readonly Regex PartSeparatorPattern = new("\\.(?!\\d)");

        private static Formula ReadParts(string code, RingClosures allClosures)
        {
            Formula formula = null;
            foreach (var partCode in PartSeparatorPattern.Split(code))
            {
                var ringClosures = new RingClosures();
                var part = CreateGroupFromString(SplitSymbols(partCode), ringClosures);
                ringClosures.AddBondsTo(part);
                allClosures.Sides.AddRange(ringClosures.Sides);
                if (formula == null)
                {
                    formula = part;
                    continue;
                }

                if (part._structure.Count == 0 || formula._structure.Count == 0)
                    throw new FormulaDeserializationException("There is nothing before or after a dot in '" + code + "'");
                formula.AddPart(part);
            }

            return formula;
        }

        private static List<string> SplitSymbols(string code)
        {
            return Regex.Split(code.Trim(), "(?=\\p{Lu})").Where(symbol => symbol.Length > 0).ToList();
        }

        /// <summary>
        /// Read a formula. In a "linear:" one, atoms with the same number are bonded: "linear:C1CCCCC1" is cyclohexane.
        /// The ions of a salt are separated by dots: "linear:Na^1.Cl^-1".
        /// </summary>
        public static Formula Deserialize(string FROWNSstring)
        {
            return Deserialize(FROWNSstring, true);
        }

        private static Formula Deserialize(string FROWNSstring, bool addHydrogens)
        {
            try
            {
                var topologyAndFormula = FROWNSstring.Trim().Split(":");
                if (topologyAndFormula.Length != 2)
                {
                    throw new FormulaDeserializationException("Invalid FROWNS String: '" + FROWNSstring + "'");
                }

                var topology = topologyAndFormula[0];
                var formulaString = topologyAndFormula[1];
                Formula formula;
                var ringClosures = new RingClosures();
                if (topology == "linear")
                {
                    formula = ReadParts(formulaString, ringClosures);
                }
                else
                {
                    formula = Deserialize("linear:" + FormulaTopologies.GetCode(topology), false);
                    var positions = formula.GetAtoms();

                    var i = 0;
                    var var6 = formulaString.Split(",");
                    var var7 = var6.Length;

                    for (var var8 = 0; var8 < var7; ++var8)
                    {
                        var group = var6[var8];
                        if (i >= positions.Count)
                        {
                            throw new FormulaDeserializationException("Formula '" +
                                                                       FROWNSstring +
                                                                       "' has too many groups for its Topology. There should be " +
                                                                       positions.Count + ".");
                        }

                        var sideChain = string.IsNullOrWhiteSpace(group)
                            ? new Formula(new Atom(Element.Hydrogen))
                            : CreateGroupFromString(SplitSymbols(group), ringClosures);

                        //TODO: add way to specify the bond type
                        formula.MoveToAtom(positions[i]).AddGroup(sideChain);
                        ++i;
                    }
                }

                ringClosures.AddBondsTo(formula);
                if (addHydrogens) formula.AddAllHydrogens();
                formula.SetSides(ringClosures.Sides);

                return formula;
            }
            catch (Exception var11)
            {
                throw new("Could not parse FROWNS String '" + FROWNSstring + "'", var11);
            }
        }

        // An element, its ring numbers with their bonds, a star for a single electron, its charge and the bond to the next
        // atom, as "C1=2^-1=" or "N*=". A letter after a double bond tells its side, see FindSides
        private static readonly Regex SymbolPattern =
            new(@"^(?<element>\p{L}+)(?<ring>[=#~]?\d)*(?<single>\*{0,2})(\^(?<charge>[-+.\d]+))?([=#~]|=(?<side>[ez]))?$");

        private static Formula CreateGroupFromString(IReadOnlyList<string> symbols, RingClosures ringClosures)
        {
            var formula = new Formula();
            var hasFormulaBeenInstantiated = false;
            
            var nextAtomBond = Bond.BondType.Single;
            Atom lastAtom = null;
            char? nextAtomSide = null;

            var i = 0;
            while (i < symbols.Count)
            {
                if (Regex.IsMatch(symbols[i], ".*\\)"))
                {
                    throw new Exception(
                        "Chain bond type symbols must preceed side groups; for example chloroethene must be 'linear:C=(Cl)C' and not 'linear:C(Cl)=C'.");
                }

                Dictionary<Formula, (Bond.BondType Bond, char? Side)> groupsToAdd = new();
                var thisAtomBond = nextAtomBond;
                var thisAtomSide = nextAtomSide;
                string symbol;
                
                if (!symbols[i].Contains("("))
                {
                    symbol = symbols[i];
                }
                else
                {
                    var groupBond = ReadTrailingBond(symbols[i]);
                    
                    symbol = symbols[i][..symbols[i].IndexOf('(')];
                    
                    var brackets = 1;
                    var subSymbols = new List<string>();

                    while (brackets > 0)
                    {
                        i++;
                        var added = false;

                        for (var j = 0; j < symbols[i].Length; ++j)
                        {
                            var c = symbols[i][j];
                            switch (c)
                            {
                                case ')':
                                    --brackets;
                                    break;
                                case '(':
                                    ++brackets;
                                    break;
                            }

                            if (brackets != 0) continue;
                            subSymbols.Add(symbols[i][..j]);
                            groupsToAdd.Add(CreateGroupFromString(subSymbols, ringClosures), groupBond);
                            subSymbols = new List<string>();
                            groupBond = ReadTrailingBond(symbols[i]);
                            added = true;
                        }

                        if (!added)
                        {
                            subSymbols.Add(symbols[i]);
                        }
                    }
                }

                var match = SymbolPattern.Match(symbol);
                if (!match.Success) throw new Exception("Cannot read '" + symbol + "'");

                (nextAtomBond, nextAtomSide) = ReadTrailingBond(symbol);

                var element = ElementProperty.GetElementProperty(match.Groups["element"].Value).GetElement();
                var charge = match.Groups["charge"].Success
                    ? float.Parse(match.Groups["charge"].Value, CultureInfo.InvariantCulture)
                    : 0.0f;
                var ringNumbers = match.Groups["ring"].Captures.Select(capture => capture.Value).ToList();

                // The first number of an R-Group is its own
                var rGroupNumber = 0;
                if (element == Element.RGroup && ringNumbers.Count > 0)
                {
                    rGroupNumber = ringNumbers[0][^1] - '0';
                    ringNumbers.RemoveAt(0);
                }

                var atom = new Atom(element, charge, match.Groups["single"].Length)
                {
                    RGroupNumber = rGroupNumber
                };

                foreach (var number in ringNumbers)
                {
                    ringClosures.Add(number[^1], atom,
                        number.Length > 1 ? BondSerialize.Deserialize(number[0]) : null);
                }

                // Add the Atom to the Formula
                if (hasFormulaBeenInstantiated)
                { //if this is not the first Atom
                    formula.AddGroup(new Formula(atom), false, thisAtomBond);
                    if (thisAtomSide.HasValue) ringClosures.Sides.Add((lastAtom, atom, thisAtomSide.Value));
                }
                else
                {
                    formula = new Formula(atom);
                    hasFormulaBeenInstantiated = true;
                }

                foreach (var (group, (bond, side)) in groupsToAdd)
                {
                    formula.AddGroup(group, true, bond);
                    if (side.HasValue) ringClosures.Sides.Add((atom, group._startAtom, side.Value));
                }

                lastAtom = atom;

                i++;
            }

            return formula;
        }

        /// <returns> The bond at the end of a symbol, and its letter if it has one </returns>
        private static (Bond.BondType Bond, char? Side) ReadTrailingBond(string symbol)
        {
            var hasSide = symbol.Length > 1 && symbol[^2] == '=' && symbol[^1] is SameSide or OtherSide;
            return hasSide ? (Bond.BondType.Double, symbol[^1]) : (BondSerialize.Deserialize(symbol[^1]), null);
        }
    }
}
