using System.Collections.Generic;
using System.Linq;
using System.Text;
using com.ethnicthv.chemlab.engine.api.element;
using com.ethnicthv.chemlab.engine.molecule;

namespace com.ethnicthv.chemlab.engine.equation
{
    /// <summary>
    /// Writes formulas as they are in textbooks: CH3COOH and not C2H4O2, NaHCO3 and not NaCO3H. Without small numbers, see
    /// <see cref="Format"/>.
    /// </summary>
    public static class TextbookFormula
    {
        private static readonly Dictionary<Molecule, string> Names = new()
        {
            [Molecules.Water] = "H2O",
            [Molecules.Hydroxide] = "OH",
            [Molecules.Oleum] = "H2S2O7",
            [Molecules.SulfuricAcid] = "H2SO4",
            [Molecules.Hydrogensulfate] = "HSO4",
            [Molecules.Sulfate] = "SO4",
            [Molecules.SulfurDioxide] = "SO2",
            [Molecules.Hydrogensulfite] = "HSO3",
            [Molecules.Sulfite] = "SO3",
            [Molecules.NitricOxide] = "NO",
            [Molecules.NitrogenDioxide] = "NO2",
            [Molecules.NitricAcid] = "HNO3",
            [Molecules.Nitrate] = "NO3",
            [Molecules.Nitrite] = "NO2",
            [Molecules.NitrousAcid] = "HNO2",
            [Molecules.Chlorate] = "ClO3",
            [Molecules.CarbonDioxide] = "CO2",
            [Molecules.Hydrogencarbonate] = "HCO3",
            [Molecules.Carbonate] = "CO3",
            [Molecules.HydrochloricAcid] = "HCl",
            [Molecules.HydrobromicAcid] = "HBr",
            [Molecules.HypochlorousAcid] = "HClO",
            [Molecules.Hypochlorite] = "ClO",
            [Molecules.Ammonia] = "NH3",
            [Molecules.Ammonium] = "NH4",
            [Molecules.IronTribromide] = "FeBr3",
            [Molecules.TetraamminecopperIon] = "[Cu(NH3)4]",
            [Molecules.DiamminesilverIon] = "[Ag(NH3)2]",
            [Molecules.TetraamminezincIon] = "[Zn(NH3)4]",
            [Molecules.HexaamminenickelIon] = "[Ni(NH3)6]",
            [Molecules.Zincate] = "[Zn(OH)4]",
            [Molecules.Aluminate] = "[Al(OH)4]",
            [Molecules.AceticAcid] = "CH3COOH",
            [Molecules.Acetate] = "CH3COO",
            [Molecules.Ethanol] = "C2H5OH",
            [Molecules.EthylAcetate] = "CH3COOC2H5",
            [Molecules.Benzene] = "C6H6",
            [Molecules.Toluene] = "C6H5CH3",
            [Molecules.Phenol] = "C6H5OH",
            [Molecules.Phenolate] = "C6H5O",
            [Molecules.Aniline] = "C6H5NH2",
            [Molecules.Anilinium] = "C6H5NH3",
            [Molecules.IronNitrosylIon] = "[Fe(NO)]",
            [Molecules.BenzenediazoniumIon] = "C6H5N2",
            [Molecules.Naphthol] = "C10H7OH",
            [Molecules.Naphtholate] = "C10H7O",
            [Molecules.HydroxyAzobenzene] = "C6H5N2C6H4OH",
            [Molecules.SudanI] = "C6H5N2C10H6OH",
            [Molecules.BenzoicAcid] = "C6H5COOH",
            [Molecules.Benzoate] = "C6H5COO",
            [Molecules.Nitrobenzene] = "C6H5NO2",
            [Molecules.Bromobenzene] = "C6H5Br",
            [Molecules.Chlorobenzene] = "C6H5Cl",
            [Molecules.Iodobenzene] = "C6H5I",
            [Molecules.Propylamine] = "C3H7NH2",
            [Molecules.Propylammonium] = "C3H7NH3",
            [Molecules.Propanol] = "C3H7OH",
            [Molecules.DichlorocuprateIon] = "[CuCl2]",
            [Molecules.DibromocuprateIon] = "[CuBr2]",
            [Molecules.BenzenesulfonicAcid] = "C6H5SO3H",
            [Molecules.Iodine] = "I2",
            [Molecules.Triiodide] = "I3",
            [Molecules.Iodate] = "IO3",
            [Molecules.Bromate] = "BrO3",
            [Molecules.Permanganate] = "MnO4",
            [Molecules.Chromate] = "CrO4",
            [Molecules.Dichromate] = "Cr2O7",
            [Molecules.Thiosulfate] = "S2O3",
            [Molecules.Tetrathionate] = "S4O6",
            [Molecules.Manganate] = "MnO4",
            [Molecules.HydrogenPeroxide] = "H2O2",
            [Molecules.Hydroperoxide] = "HO2",
            [Molecules.Hypoiodite] = "IO",
            [Molecules.HydrogenSulfide] = "H2S",
            [Molecules.Hydrogensulfide] = "HS",
            [Molecules.Chromite] = "[Cr(OH)4]",
            [Molecules.Plumbite] = "[Pb(OH)3]",
            [Molecules.Thiocyanate] = "SCN",
            [Molecules.IronThiocyanateIon] = "[Fe(SCN)]",
            [Molecules.IronHydroxideIon] = "[Fe(OH)]",
            [Molecules.IronHydroxideColloid] = "Fe(OH)3",
            [Molecules.AluminumHydroxideIon] = "[Al(OH)]",
            [Molecules.ChromiumHydroxideIon] = "[Cr(OH)]",
            [Molecules.SilverThiosulfateIon] = "[Ag(S2O3)2]",
            [Molecules.Tartrate] = "C4H4O6",
            [Molecules.CopperTartrateIon] = "[Cu(OH)2(C4H4O6)]",
            [Molecules.Iodoform] = "CHI3",
            [Molecules.Sulfur] = "S",
            [Molecules.Charcoal] = "C",
            [Molecules.CarbonMonoxide] = "CO",
            [Molecules.NitrousOxide] = "N2O",
            [Molecules.Chloroform] = "CHCl3",
            [Molecules.Methanol] = "CH3OH",
            [Molecules.Isopropanol] = "(CH3)2CHOH",
            [Molecules.TertButanol] = "(CH3)3COH",
            [Molecules.Glycerol] = "C3H5(OH)3",
            [Molecules.Acetaldehyde] = "CH3CHO",
            [Molecules.Propanal] = "C2H5CHO",
            [Molecules.Acetone] = "CH3COCH3",
            [Molecules.Hexane] = "C6H14",
            [Molecules.Cyclohexene] = "C6H10",
            [Molecules.Ethylene] = "C2H4",
            [Molecules.Acetylene] = "C2H2",
            [Molecules.Bromoethane] = "C2H5Br",
            [Molecules.TertButylChloride] = "(CH3)3CCl",
            [Molecules.AceticAnhydride] = "(CH3CO)2O",
            [Molecules.AcetylChloride] = "CH3COCl",
            [Molecules.Acetamide] = "CH3CONH2",
            [Molecules.SalicylicAcid] = "HOC6H4COOH",
            [Molecules.Aspirin] = "CH3COOC6H4COOH",
            [Molecules.Tributyrin] = "(C3H7COO)3C3H5"
        };

        /// <returns> Without the charge of an ion </returns>
        public static string Write(Molecule molecule)
        {
            if (Names.TryGetValue(molecule, out var name)) return name;
            return molecule.IsSalt ? WriteSalt(molecule) : WriteAtoms(molecule);
        }

        /// <summary>
        /// The formula of the salt or the acid that some ions make.
        /// </summary>
        public static string Write(Molecule positive, int count, Molecule negative, int otherCount)
        {
            var (first, second) = (WritePart(positive, count), WritePart(negative, otherCount));
            //Note: the ions of organic acids come first, as in CH3COONa
            return IsOrganic(negative) ? second + first : first + second;
        }

        /// <summary>
        /// With small numbers for a text that knows rich tags.
        /// </summary>
        public static string Format(string formula)
        {
            var text = new StringBuilder();
            for (var i = 0; i < formula.Length; i++)
            {
                var isSmall = char.IsDigit(formula[i]) && i > 0 && IsAfterAtom(i);
                if (isSmall) text.Append("<sub>").Append(formula[i]).Append("</sub>");
                else text.Append(formula[i]);
            }

            return text.ToString().Replace("</sub><sub>", "");

            bool IsAfterAtom(int index)
            {
                while (index > 0 && char.IsDigit(formula[index])) index--;
                return char.IsLetter(formula[index]) || formula[index] is ')' or ']';
            }
        }

        internal static bool IsOrganic(Molecule ion)
        {
            var atoms = ion.GetMolecularFormula();
            return atoms.ContainsKey(Element.Carbon) && ion != Molecules.Carbonate && ion != Molecules.Hydrogencarbonate &&
                   ion != Molecules.Thiocyanate && ion != Molecules.IronThiocyanateIon && ion != Molecules.CopperTartrateIon;
        }

        private static string WritePart(Molecule ion, int count)
        {
            var text = Write(ion);
            if (count == 1) return text;
            var isOneAtom = ion.GetAtoms().Count == 1 || text.EndsWith("]");
            return (isOneAtom ? text : "(" + text + ")") + count;
        }

        private static string WriteSalt(Molecule salt)
        {
            var ions = salt.Ions.Where(part => part.Ion.IsIon()).ToList();
            var water = salt.Ions.Where(part => !part.Ion.IsIon())
                .Select(part => "·" + (part.Count > 1 ? part.Count.ToString() : "") + Write(part.Ion));
            //Note: Fe3O4 has two kinds of iron
            var parts = ions.GroupBy(part => Write(part.Ion)).Select(same => (same.First().Ion, Count: same.Sum(part => part.Count)))
                .OrderByDescending(part => part.Ion.GetCharge()).ToList();
            var text = parts.Count == 2 && parts[0].Ion.GetCharge() > 0 && parts[1].Ion.GetCharge() < 0
                ? Write(parts[0].Ion, parts[0].Count, parts[1].Ion, parts[1].Count)
                : string.Concat(parts.Select(part => WritePart(part.Ion, part.Count)));
            return text + string.Concat(water);
        }

        //Note: carbon, hydrogen and then the others by their letter, as usual for new organic molecules
        private static string WriteAtoms(Molecule molecule)
        {
            var atoms = molecule.GetAtoms().GroupBy(atom => atom.GetElement())
                .Select(same => (Element: same.Key, same.First().GetProperty().Symbol, Count: same.Count())).ToList();
            var isOrganic = atoms.Any(atom => atom.Element == Element.Carbon);
            return string.Concat(atoms.OrderBy(atom => !isOrganic ? 0 : atom.Element == Element.Carbon ? 0 : atom.Element == Element.Hydrogen ? 1 : 2)
                .ThenBy(atom => atom.Symbol).Select(atom => atom.Symbol + (atom.Count > 1 ? atom.Count.ToString() : "")));
        }
    }
}
