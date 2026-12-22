using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using com.ethnicthv.chemlab.engine.api;
using com.ethnicthv.chemlab.engine.api.atom;
using com.ethnicthv.chemlab.engine.api.element;
using com.ethnicthv.chemlab.engine.api.error.formula;

namespace com.ethnicthv.chemlab.engine.formula
{
    public partial class Formula
    {
        public string Serialize()
        {
            if (_optimumFrownsCode != null)
            {
                return _optimumFrownsCode;
            }

            var body = "";
            var prefix = IsCyclic ? _rings.Topology : "linear";
            if (!IsCyclic)
            {
                var newStructure = FormulaHelper.StripHydrogens(_structure);
                body = FormulaHelper.GetMaximumBranchWithHighestMass(newStructure).Serialize();
            }
            //TODO: serialize the branches of a cyclic formula

            _optimumFrownsCode = prefix + ":" + body;
            return _optimumFrownsCode;
        }

        public static Formula Deserialize(string FROWNSstring)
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
                if (topology == "linear")
                {
                    var symbols = Regex.Split(formulaString, "(?=\\p{Lu})").ToList();
                    symbols.Remove(symbols[0]);
                    formula = CreateGroupFromString(symbols);
                }
                else
                {
                    var t = FormulaTopology.GetTopology(topology);
                    if (t == null)
                    {
                        throw new FormulaDeserializationException(
                            "Missing base formula for Topology: " + topology);
                    }

                    formula = t.Factory.Invoke();

                    var i = 0;
                    var var6 = formulaString.Split(",");
                    var var7 = var6.Length;

                    for (var var8 = 0; var8 < var7; ++var8)
                    {
                        var group = var6[var8];
                        if (i > formula._rings.GetConnections())
                        {
                            throw new FormulaDeserializationException("Formula '" +
                                                                       FROWNSstring +
                                                                       "' has too many groups for its Topology. There should be " +
                                                                       formula._rings.GetConnections() + ".");
                        }

                        var sideChain = string.IsNullOrWhiteSpace(group)
                            ? new Formula(new Atom(Element.Hydrogen))
                            : CreateGroupFromString(Regex.Split(group, "(?=\\p{Lu})").ToList());

                        //TODO: add way to specify the bond type
                        formula.AddGroupToPosition(sideChain, i);
                        ++i;
                    }
                }

                formula.AddAllHydrogens();

                formula._optimumFrownsCode = FROWNSstring;
                return formula;
            }
            catch (Exception var11)
            {
                throw new("Could not parse FROWNS String '" + FROWNSstring + "'", var11);
            }
        }

        private static Formula CreateGroupFromString(IReadOnlyList<string> symbols)
        {
            var formula = new Formula();
            var hasFormulaBeenInstantiated = false;
            
            var nextAtomBond = Bond.BondType.Single;

            var i = 0;
            while (i < symbols.Count)
            {
                if (Regex.IsMatch(symbols[i], ".*\\)"))
                {
                    throw new Exception(
                        "Chain bond type symbols must preceed side groups; for example chloroethene must be 'linear:C=(Cl)C' and not 'linear:C(Cl)=C'.");
                }

                Dictionary<Formula, Bond.BondType> groupsToAdd = new();
                var thisAtomBond = nextAtomBond;
                string symbol;
                
                if (!symbols[i].Contains("("))
                {
                    symbol = symbols[i];
                }
                else
                {
                    var groupBond = FormulaHelper.TrailingBondType(symbols[i]);
                    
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
                            groupsToAdd.Add(CreateGroupFromString(subSymbols), groupBond);
                            subSymbols = new List<string>();
                            groupBond = FormulaHelper.TrailingBondType(symbols[i]);
                            added = true;
                        }

                        if (!added)
                        {
                            subSymbols.Add(symbols[i]);
                        }
                    }
                }

                var stripBond = true;
                nextAtomBond = Bond.BondType.Single;
                switch (symbol[^1])
                {
                    case '=':
                        nextAtomBond = Bond.BondType.Double;
                        break;
                    case '#':
                        nextAtomBond = Bond.BondType.Triple;
                        break;
                    case '~':
                        nextAtomBond = Bond.BondType.Aromatic;
                        break;
                    default:
                        stripBond = false;
                        break;
                }

                if (stripBond) symbol = symbol[..^1];

                // Check for charge
                var charge = 0.0f;
                var symbolAndCharge = symbol.Split("^");
                
                if (symbolAndCharge.Length != 1)
                {
                    symbol = symbolAndCharge[0];
                    charge = float.Parse(symbolAndCharge[1], CultureInfo.InvariantCulture);
                }

                // Check if this is a numbered R-Group
                var lastChar = symbol[^1];
                var rGroupNumber = 0;
                if (char.IsDigit(lastChar))
                {
                    symbol = symbol[..^1];
                    rGroupNumber = int.Parse((lastChar - '0').ToString());
                }

                var atom = new Atom(ElementProperty.GetElementProperty(symbol).GetElement(), charge)
                {
                    RGroupNumber = rGroupNumber
                };
                
                // Add the Atom to the Formula
                if (hasFormulaBeenInstantiated)
                { //if this is not the first Atom
                    formula.AddGroup(new Formula(atom), false, thisAtomBond);
                }
                else
                {
                    formula = new Formula(atom);
                    hasFormulaBeenInstantiated = true;
                }

                foreach (var group in groupsToAdd.Keys)
                {
                    formula.AddGroup(group, true, groupsToAdd[group]);
                }

                i++;
            }

            return formula;
        }
    }
}
