using com.ethnicthv.chemlab.engine.api.atom;
using com.ethnicthv.chemlab.engine.api.element;
using com.ethnicthv.chemlab.engine.api.molecule;
using com.ethnicthv.chemlab.engine.formula;
using UnityEngine;

namespace com.ethnicthv.chemlab.engine.molecule
{
    public class Molecules
    {
        private static Molecule.Builder Builder()
        {
            return Molecule.Builder.Create(false);
        }

        //Note: the latent heats are measured at the boiling point or near it, most of them from https://webbook.nist.gov. Oxygen,
        // bromine, iodine, hydrogen and ammonia are from https://en.wikipedia.org/wiki/Enthalpy_of_vaporization. The one of acetic acid is
        // small as its steam stays together in pairs. Without a value it is estimated, see Molecule.EstimateLatentHeat
        //Note: the growth of the heat is chosen so that the vapor pressure is the one of steam tables, 0.0313 atmospheres at 25 degrees
        public static readonly Molecule Water = Builder().ID("water")
            .Structure(Formula.Deserialize("linear:HOH")).BoilingPoint(100.0F).Density(1000.0F)
            .SpecificHeatCapacity(4160.0F).LatentHeat(40650.0F).VaporHeatGrowth(52).Tag(MoleculeTag.Solvent)
            .Build();

        public static readonly Molecule Proton = Builder().ID("proton")
            .Structure(Formula.Deserialize("linear:H^1")).Build();

        public static readonly Molecule Hydroxide = Builder().ID("hydroxide")
            .Structure(Formula.Deserialize("linear:HO^-1")).Density(900.0F).Build();

        public static readonly Molecule Oleum = Builder().ID("oleum")
            .Structure(Formula.Deserialize("linear:HOS(=O)(=O)OS(=O)(=O)OH"))
            .BoilingPoint(10.0F).Density(1820.0F).SpecificHeatCapacity(2600.0F)
            .Tag(MoleculeTag.AcutelyToxic).Build();

        public static readonly Molecule SulfuricAcid = Builder().ID("sulfuric_acid")
            .Structure(Formula.Deserialize("linear:OS(=O)(=O)O")).BoilingPoint(337.0F)
            .Density(1830.2F).MolarHeatCapacity(83.68F).Tag(MoleculeTag.AcutelyToxic)
            .Build();

        public static readonly Molecule Sodium = Builder().ID("sodium")
            .Structure(Formula.Deserialize("linear:Na")).Solid().Build();

        public static readonly Molecule SodiumIon = Builder().ID("sodium_ion")
            .Structure(Formula.Deserialize("linear:Na^1")).Density(900.0F).Build();

        public static readonly Molecule Chloride = Builder().ID("chloride")
            .Structure(Formula.Deserialize("linear:Cl^-1")).Build();

        public static readonly Molecule Copper = Builder().ID("copper")
            .Structure(Formula.Deserialize("linear:Cu")).Solid().Build();

        // Only in its solids, as there is nearly none of it in water
        public static readonly Molecule Copper1Ion = Builder().ID("copper_I_ion")
            .Structure(Formula.Deserialize("linear:Cu^1")).Density(900.0F).Build();

        public static readonly Molecule Copper2Ion = Builder().ID("copper_II_ion")
            .Structure(Formula.Deserialize("linear:Cu^2")).Density(900.0F)
            .Color(unchecked((int)0x803898E0)).Build();

        public static readonly Molecule Hydrogen = Builder().ID("hydrogen")
            .Structure(Formula.Deserialize("linear:HH"))
            .BoilingPointInKelvins(20.271f).LatentHeat(899f)
            .UnsolvableGas()
            .Density(70.85f)
            .MolarHeatCapacity(28.84f)
            .Burnable()
            .BurnColor(new Color(0.4f, 0.6f, 1.0f), 0.3f)
            .Build();

        public static readonly Molecule Oxygen = Builder().ID("oxygen")
            .Structure(Formula.Deserialize("linear:O=O"))
            .BoilingPointInKelvins(90.19f).LatentHeat(6820f).UnsolvableGas().Density(1141f).MolarHeatCapacity(29.4f)
            .Build();

        public static readonly Molecule Nitrogen = Builder().ID("nitrogen")
            .Structure(Formula.Deserialize("linear:N#N"))
            .BoilingPointInKelvins(77.36f).LatentHeat(5600f).UnsolvableGas().Density(807f).MolarHeatCapacity(29.1f)
            .Build();

        //Note: its carbon has two electrons that no bond uses
        public static readonly Molecule CarbonMonoxide = Builder().ID("carbon_monoxide")
            .Structure(Formula.Deserialize("linear:C**=O"))
            .BoilingPoint(-191.5f).LatentHeat(6000f).UnsolvableGas().Density(789f).MolarHeatCapacity(29.1f)
            .Tag(MoleculeTag.AcutelyToxic)
            .Build();

        //Note: water would take some of it, but here it only comes from dry crystals
        public static readonly Molecule NitrousOxide = Builder().ID("nitrous_oxide")
            .Structure(Formula.Deserialize("linear:N^-1=N^1=O"))
            .BoilingPoint(-88.5f).LatentHeat(16500f).UnsolvableGas().Density(1223f).MolarHeatCapacity(38.6f)
            .Build();

        public static readonly Molecule Chlorine = Builder().ID("chlorine")
            .Structure(Formula.Deserialize("linear:ClCl"))
            .BoilingPoint(-34f).Density(1562f).MolarHeatCapacity(33.9f).LatentHeat(20410f).GasSolubility(0.062, -25)
            .Color(unchecked((int)0x60C8DC50)).GasColor(new Color(0.78f, 0.86f, 0.3f))
            .Tag(MoleculeTag.AcutelyToxic).Tag(MoleculeTag.Smelly)
            .Build();

        public static readonly Molecule NitricOxide = Builder().ID("nitric_oxide")
            .Structure(Formula.Deserialize("linear:N*=O"))
            //Note: from the compilation of Sander: https://webbook.nist.gov/cgi/cbook.cgi?ID=C10102439&Mask=10
            .BoilingPoint(-151.8f).GasSolubility(0.0019, -12.5).Density(1269f).MolarHeatCapacity(29.8f)
            .Tag(MoleculeTag.AcutelyToxic)
            .Build();

        public static readonly Molecule NitrogenDioxide = Builder().ID("nitrogen_dioxide")
            .Structure(Formula.Deserialize("linear:O=N*=O"))
            .BoilingPoint(21.2f).Density(1449f).MolarHeatCapacity(37.2f)
            .Color(unchecked((int)0xC0A0461E)).GasColor(new Color(0.63f, 0.27f, 0.12f))
            .Tag(MoleculeTag.AcutelyToxic).Tag(MoleculeTag.AcidRain)
            .Build();

        public static readonly Molecule SulfurDioxide = Builder().ID("sulfur_dioxide")
            .Structure(Formula.Deserialize("linear:O=S=O"))
            .BoilingPoint(-10f).LatentHeat(24900f).Density(1435f).MolarHeatCapacity(39.9f).GasSolubility(1.4, -26.2)
            .Tag(MoleculeTag.AcutelyToxic).Tag(MoleculeTag.AcidRain).Tag(MoleculeTag.Smelly)
            .Build();

        public static readonly Molecule CarbonDioxide = Builder().ID("carbon_dioxide")
            .Structure(Formula.Deserialize("linear:O=C=O"))
            .BoilingPoint(-78.5f).LatentHeat(25200f).Density(1101f).MolarHeatCapacity(37.1f).GasSolubility(0.034, -19.75)
            .Build();

        public static readonly Molecule HydrochloricAcid = Builder().ID("hydrochloric_acid")
            .Structure(Formula.Deserialize("linear:ClH")).BoilingPoint(-85.05f).LatentHeat(16200f)
            .Density(1490f).SpecificHeatCapacity(798.1f)
            .Tag(MoleculeTag.AcutelyToxic).Tag(MoleculeTag.OzoneDepleter)
            .Build();

        //Note: it is only known in water
        public static readonly Molecule HypochlorousAcid = Builder().ID("hypochlorous_acid")
            .Structure(Formula.Deserialize("linear:OCl")).BoilingPoint(100f)
            .Tag(MoleculeTag.AcutelyToxic).Tag(MoleculeTag.Smelly)
            .Build();

        public static readonly Molecule Hypochlorite = Builder().ID("hypochlorite")
            .Structure(Formula.Deserialize("linear:ClO^-1"))
            .Tag(MoleculeTag.Smelly)
            .Build();

        public static readonly Molecule Hydrogensulfite = Builder().ID("hydrogensulfite")
            .Structure(Formula.Deserialize("linear:OS(=O)O^-1"))
            .Tag(MoleculeTag.AcidRain)
            .Build();

        public static readonly Molecule Sulfite = Builder().ID("sulfite")
            .Structure(Formula.Deserialize("linear:O^-1S(=O)O^-1"))
            .Build();

        public static readonly Molecule Hydrogensulfate = Builder().ID("hydrogensulfate")
            .Structure(Formula.Deserialize("linear:O=S(=O)(OH)O^-1"))
            .Tag(MoleculeTag.AcidRain)
            .Build();

        public static readonly Molecule AceticAcid = Builder().ID("acetic_acid")
            .Structure(Formula.Deserialize("linear:CC(=O)OH"))
            .BoilingPoint(118.5f).LatentHeat(23700f).Density(1049f).MolarHeatCapacity(123.1f)
            .Tag(MoleculeTag.Smelly).Tag(MoleculeTag.Smog)
            .Build();

        public static readonly Molecule Acetate = Builder().ID("acetate")
            .Structure(Formula.Deserialize("linear:CC~(~O^-0.5)O^-0.5"))
            .Tag(MoleculeTag.Smelly).Tag(MoleculeTag.Smog)
            .Build();

        public static readonly Molecule Ammonium = Builder()
            .ID("ammonium")
            .Structure(Formula.Deserialize("linear:N^1"))
            .Build();
        
        public static readonly Molecule Ammonia = Builder()
            .ID("ammonia")
            .Structure(Formula.Deserialize("linear:N"))
            .BoilingPoint(-33.34f).LatentHeat(23350f)
            .Density(900f) // Ammonium hydroxide has a density of ~0.9gcm^-3
            .MolarHeatCapacity(80f)
            .GasSolubility(28, -34)
            .Tag(MoleculeTag.Refrigerant)
            .Tag(MoleculeTag.Smelly)
            .Build();
        
        public static readonly Molecule Sulfate = Builder().ID("sulfate")
            .Structure(Formula.Deserialize("linear:O^-1S(=O)(=O)O^-1")).Tag(MoleculeTag.AcidRain)
            .Build();

        public static readonly Molecule NitricAcid = Builder().ID("nitric_acid")
            .Structure(Formula.Deserialize("linear:HON^1(=O)O^-1"))
            .BoilingPoint(83f).LatentHeat(38600f).Density(1512f).MolarHeatCapacity(109.9f)
            .Tag(MoleculeTag.AcutelyToxic).Tag(MoleculeTag.AcidRain)
            .Build();

        public static readonly Molecule Nitrate = Builder().ID("nitrate")
            .Structure(Formula.Deserialize("linear:O^-1N^1(=O)O^-1"))
            .Build();

        public static readonly Molecule Bromine = Builder().ID("bromine")
            .Structure(Formula.Deserialize("linear:BrBr"))
            .BoilingPoint(58.8f).LatentHeat(30000f).Density(3102.8f).MolarHeatCapacity(75.7f)
            .Color(unchecked((int)0xC08C2A0F)).GasColor(new Color(0.65f, 0.25f, 0.1f))
            .Tag(MoleculeTag.AcutelyToxic).Tag(MoleculeTag.OzoneDepleter)
            .Build();

        public static readonly Molecule HydrobromicAcid = Builder().ID("hydrobromic_acid")
            .Structure(Formula.Deserialize("linear:HBr"))
            .BoilingPoint(-66.8f).Density(1490f).MolarHeatCapacity(29.1f)
            .Tag(MoleculeTag.AcutelyToxic)
            .Build();

        public static readonly Molecule Bromide = Builder().ID("bromide")
            .Structure(Formula.Deserialize("linear:Br^-1")).Build();

        //Note: it is never a crystal here, what does not dissolve is a dark liquid
        public static readonly Molecule Iodine = Builder().ID("iodine")
            .Structure(Formula.Deserialize("linear:II"))
            .BoilingPoint(184.3f).LatentHeat(41600f).Density(4930f).MolarHeatCapacity(54.4f)
            .Color(unchecked((int)0xE08A3A10)).GasColor(new Color(0.55f, 0.2f, 0.65f))
            .Tag(MoleculeTag.AcutelyToxic)
            .Build();

        public static readonly Molecule Iodide = Builder().ID("iodide")
            .Structure(Formula.Deserialize("linear:I^-1")).Build();

        // Iodine that iodide holds in the water
        public static readonly Molecule Triiodide = Builder().ID("triiodide")
            .Structure(Formula.Deserialize("linear:II^-1I")).Color(unchecked((int)0xE0903008)).Build();

        public static readonly Molecule Iodate = Builder().ID("iodate")
            .Structure(Formula.Deserialize("linear:O=I(=O)O^-1")).Build();

        public static readonly Molecule Bromate = Builder().ID("bromate")
            .Structure(Formula.Deserialize("linear:O=Br(=O)O^-1")).Build();

        public static readonly Molecule Permanganate = Builder().ID("permanganate")
            .Structure(Formula.Deserialize("linear:O=Mn(=O)(=O)O^-1")).Color(unchecked((int)0xFF8A0A82)).Build();

        public static readonly Molecule Chromate = Builder().ID("chromate")
            .Structure(Formula.Deserialize("linear:O^-1Cr(=O)(=O)O^-1")).Color(unchecked((int)0xE0F0D800)).Build();

        public static readonly Molecule Dichromate = Builder().ID("dichromate")
            .Structure(Formula.Deserialize("linear:O^-1Cr(=O)(=O)OCr(=O)(=O)O^-1")).Color(unchecked((int)0xF0F07000)).Build();

        public static readonly Molecule ManganeseIon = Builder().ID("manganese_II_ion")
            .Structure(Formula.Deserialize("linear:Mn^2")).Density(900.0F).Build();

        public static readonly Molecule ChromiumIon = Builder().ID("chromium_III_ion")
            .Structure(Formula.Deserialize("linear:Cr^3")).Density(900.0F).Build();

        public static readonly Molecule Thiosulfate = Builder().ID("thiosulfate")
            .Structure(Formula.Deserialize("linear:O^-1S(=S)(=O)O^-1")).Build();

        public static readonly Molecule Tetrathionate = Builder().ID("tetrathionate")
            .Structure(Formula.Deserialize("linear:O^-1S(=O)(=O)SSS(=O)(=O)O^-1")).Build();

        public static readonly Molecule Manganate = Builder().ID("manganate")
            .Structure(Formula.Deserialize("linear:O^-1Mn(=O)(=O)O^-1")).Color(unchecked((int)0xF0107838)).Build();

        // Hydrogen peroxide loses its first proton in a base. It has no color, and breaks up before it boils
        public static readonly Molecule HydrogenPeroxide = Builder().ID("hydrogen_peroxide")
            .Structure(Formula.Deserialize("linear:OO")).BoilingPoint(150.2f).Density(1450f).MolarHeatCapacity(89.1f).Build();

        public static readonly Molecule Hydroperoxide = Builder().ID("hydroperoxide")
            .Structure(Formula.Deserialize("linear:OO^-1")).Build();

        public static readonly Molecule Hypoiodite = Builder().ID("hypoiodite")
            .Structure(Formula.Deserialize("linear:IO^-1")).Build();

        public static readonly Molecule HydrogenSulfide = Builder().ID("hydrogen_sulfide")
            .Structure(Formula.Deserialize("linear:S")).BoilingPoint(-60.3f).LatentHeat(19500f).Density(949f).MolarHeatCapacity(34.2f)
            .GasSolubility(0.1, -19.1).Tag(MoleculeTag.AcutelyToxic).Tag(MoleculeTag.Smelly).Build();

        public static readonly Molecule Hydrogensulfide = Builder().ID("hydrogensulfide")
            .Structure(Formula.Deserialize("linear:S^-1")).Tag(MoleculeTag.Smelly).Build();

        public static readonly Molecule Sulfide = Builder().ID("sulfide")
            .Structure(Formula.Deserialize("linear:S^-2")).Build();

        public static readonly Molecule LeadIon = Builder().ID("lead_II_ion")
            .Structure(Formula.Deserialize("linear:Pb^2")).Density(900.0F).Build();

        public static readonly Molecule Chromite = Builder().ID("chromite")
            .Structure(Formula.Deserialize("linear:OCr^-1(O)(O)O")).MolarHeatCapacity(300F)
            .Color(unchecked((int)0xA0207840)).Build();

        public static readonly Molecule Plumbite = Builder().ID("plumbite")
            .Structure(Formula.Deserialize("linear:OPb^-1(O)O")).MolarHeatCapacity(250F).Build();

        public static readonly Molecule Thiocyanate = Builder().ID("thiocyanate")
            .Structure(Formula.Deserialize("linear:N^-1=C=S")).Build();

        public static readonly Molecule IronThiocyanateIon = Builder().ID("iron_III_thiocyanate_ion")
            .Structure(Formula.Deserialize("linear:Fe^2N=C=S")).MolarHeatCapacity(150F)
            .Color(unchecked((int)0xFFA00C0C)).Build();

        // The brown ring that shows nitrate. It takes light at 451 and 585 nm, see IonComplex
        public static readonly Molecule IronNitrosylIon = Builder().ID("iron_II_nitrosyl_ion")
            .Structure(Formula.Deserialize("linear:Fe^2N=O")).MolarHeatCapacity(150F)
            //Note: a few millimoles in a liter are brown between a lot of pale green iron. Estimated
            .Color(unchecked((int)0xF0603010)).ColorStrength(150).Build();

        // What is left of the dissolved metal ions when the water that they hold loses a proton
        public static readonly Molecule IronHydroxideIon = Builder().ID("iron_III_hydroxide_ion")
            .Structure(Formula.Deserialize("linear:Fe^2O")).MolarHeatCapacity(100F).Color(unchecked((int)0xE0D07818)).Build();

        public static readonly Molecule AluminumHydroxideIon = Builder().ID("aluminum_hydroxide_ion")
            .Structure(Formula.Deserialize("linear:Al^2O")).MolarHeatCapacity(100F).Build();

        public static readonly Molecule ChromiumHydroxideIon = Builder().ID("chromium_III_hydroxide_ion")
            .Structure(Formula.Deserialize("linear:Cr^2O")).MolarHeatCapacity(100F).Color(unchecked((int)0xA0206848)).Build();

        // What fixer makes of the silver salts of a photo
        public static readonly Molecule SilverThiosulfateIon = Builder().ID("silver_thiosulfate_ion")
            .Structure(Formula.Deserialize("linear:O^-1S(=O)(=O)SAg^-1SS(=O)(=O)O^-1")).MolarHeatCapacity(300F).Build();

        // What hydrochloric and hydrobromic acid make of the copper(I) salts
        public static readonly Molecule DichlorocuprateIon = Builder().ID("dichlorocuprate_I_ion")
            .Structure(Formula.Deserialize("linear:ClCu^-1Cl")).MolarHeatCapacity(150F).Build();

        public static readonly Molecule DibromocuprateIon = Builder().ID("dibromocuprate_I_ion")
            .Structure(Formula.Deserialize("linear:BrCu^-1Br")).MolarHeatCapacity(150F).Build();

        public static readonly Molecule Tartrate = Builder().ID("tartrate")
            .Structure(Formula.Deserialize("linear:O^-1C(=O)C(O)C(O)C(=O)O^-1")).Build();

        // The deep blue of Fehling's solution
        public static readonly Molecule CopperTartrateIon = Builder().ID("copper_II_tartrate_ion")
            .Structure(Formula.Deserialize("linear:OCu^-1(O)O^1C(C(=O)O^-1)C(O)C(=O)O^-1")).MolarHeatCapacity(400F)
            .Color(unchecked((int)0xF01838B0)).Build();

        // Always dissolved here, as it is only used as a catalyst
        public static readonly Molecule IronTribromide = Builder().ID("iron_III_bromide")
            .Structure(Formula.Deserialize("linear:BrFe(Br)Br"))
            .BoilingPoint(600f).Density(4500f)
            .Color(unchecked((int)0xC0782814))
            .Build();

        public static readonly Molecule Benzene = Builder().ID("benzene")
            .Structure(Formula.Deserialize("benzene:"))
            .BoilingPoint(80.1f).LatentHeat(30720f).Density(876.5f).MolarHeatCapacity(134.8f)
            .Tag(MoleculeTag.AcutelyToxic).Tag(MoleculeTag.Solvent).Tag(MoleculeTag.Smelly)
            .Build();

        public static readonly Molecule Toluene = Builder().ID("toluene")
            .Structure(Formula.Deserialize("benzene:C"))
            .BoilingPoint(110.6f).LatentHeat(33180f).Density(866.9f).MolarHeatCapacity(157.3f)
            .Tag(MoleculeTag.Solvent).Tag(MoleculeTag.Smelly)
            .Build();

        public static readonly Molecule Ethanol = Builder().ID("ethanol")
            .Structure(Formula.Deserialize("linear:CCO"))
            .BoilingPoint(78.4f).Density(789f).MolarHeatCapacity(112.4f).LatentHeat(38600f)
            .Tag(MoleculeTag.Solvent)
            .Build();

        public static readonly Molecule EthylAcetate = Builder().ID("ethyl_acetate")
            .Structure(Formula.Deserialize("linear:CC(=O)OCC"))
            .BoilingPoint(77.1f).Density(902f).MolarHeatCapacity(170f).LatentHeat(31900f)
            .Tag(MoleculeTag.Solvent).Tag(MoleculeTag.Smelly)
            .Build();

        public static readonly Molecule Methanol = Builder().ID("methanol")
            .Structure(Formula.Deserialize("linear:CO"))
            .BoilingPoint(64.7f).Density(792f).MolarHeatCapacity(81.1f).LatentHeat(35200f).Tag(MoleculeTag.Solvent).Build();

        public static readonly Molecule Isopropanol = Builder().ID("isopropanol")
            .Structure(Formula.Deserialize("linear:CC(O)C"))
            .BoilingPoint(82.6f).Density(786f).MolarHeatCapacity(161f).LatentHeat(39900f).Tag(MoleculeTag.Solvent).Build();

        public static readonly Molecule TertButanol = Builder().ID("tert_butanol")
            .Structure(Formula.Deserialize("linear:CC(C)(C)O"))
            .BoilingPoint(82.4f).Density(775f).MolarHeatCapacity(215f).LatentHeat(39100f).Build();

        public static readonly Molecule Glycerol = Builder().ID("glycerol")
            .Structure(Formula.Deserialize("linear:OCC(O)CO"))
            .BoilingPoint(290f).LatentHeat(78500f).Density(1261f).MolarHeatCapacity(219f).Build();

        public static readonly Molecule Acetaldehyde = Builder().ID("acetaldehyde")
            .Structure(Formula.Deserialize("linear:CC=O"))
            .BoilingPoint(20.2f).Density(784f).MolarHeatCapacity(89f).LatentHeat(25800f).Tag(MoleculeTag.Smelly).Build();

        public static readonly Molecule Propanal = Builder().ID("propanal")
            .Structure(Formula.Deserialize("linear:CCC=O"))
            .BoilingPoint(48f).Density(806f).MolarHeatCapacity(137f).LatentHeat(28300f).Tag(MoleculeTag.Smelly).Build();

        public static readonly Molecule Acetone = Builder().ID("acetone")
            .Structure(Formula.Deserialize("linear:CC(=O)C"))
            .BoilingPoint(56.1f).Density(785f).MolarHeatCapacity(126f).LatentHeat(29100f).Tag(MoleculeTag.Solvent).Build();

        public static readonly Molecule Hexane = Builder().ID("hexane")
            .Structure(Formula.Deserialize("linear:CCCCCC"))
            .BoilingPoint(68.7f).Density(655f).MolarHeatCapacity(195f).LatentHeat(28900f).Tag(MoleculeTag.Solvent).Build();

        public static readonly Molecule Cyclohexene = Builder().ID("cyclohexene")
            .Structure(Formula.Deserialize("linear:C1=CCCCC1"))
            .BoilingPoint(83f).Density(811f).MolarHeatCapacity(148f).LatentHeat(30500f).Tag(MoleculeTag.Smelly).Build();

        public static readonly Molecule Ethylene = Builder().ID("ethylene")
            .Structure(Formula.Deserialize("linear:C=C"))
            .BoilingPoint(-103.7f).LatentHeat(13540f).Density(568f).Build();

        public static readonly Molecule Acetylene = Builder().ID("acetylene")
            .Structure(Formula.Deserialize("linear:C#C"))
            .BoilingPoint(-84.7f).LatentHeat(16800f).Density(613f).Build();

        public static readonly Molecule Bromoethane = Builder().ID("bromoethane")
            .Structure(Formula.Deserialize("linear:CCBr"))
            .BoilingPoint(38.4f).Density(1460f).MolarHeatCapacity(101f).LatentHeat(27000f).Build();

        public static readonly Molecule TertButylChloride = Builder().ID("tert_butyl_chloride")
            .Structure(Formula.Deserialize("linear:CC(C)(C)Cl"))
            .BoilingPoint(51f).Density(840f).MolarHeatCapacity(173f).LatentHeat(27600f).Build();

        public static readonly Molecule AceticAnhydride = Builder().ID("acetic_anhydride")
            .Structure(Formula.Deserialize("linear:CC(=O)OC(=O)C"))
            .BoilingPoint(139.8f).Density(1082f).MolarHeatCapacity(168f).Tag(MoleculeTag.Smelly).Build();

        public static readonly Molecule AcetylChloride = Builder().ID("acetyl_chloride")
            .Structure(Formula.Deserialize("linear:CC(=O)Cl"))
            .BoilingPoint(51f).Density(1104f).MolarHeatCapacity(117f).LatentHeat(28700f).Tag(MoleculeTag.Smelly).Build();

        public static readonly Molecule Acetamide = Builder().ID("acetamide")
            .Structure(Formula.Deserialize("linear:CC(=O)N"))
            .BoilingPoint(221.2f).LatentHeat(63800f).Density(1159f).MolarHeatCapacity(91.3f).Build();

        public static readonly Molecule SalicylicAcid = Builder().ID("salicylic_acid")
            .Structure(Formula.Deserialize("benzene:C(=O)OH,OH"))
            .BoilingPoint(336f).Density(1443f).MolarHeatCapacity(160f).Build();

        public static readonly Molecule Aspirin = Builder().ID("aspirin")
            .Structure(Formula.Deserialize("benzene:C(=O)OH,OC(=O)C"))
            .BoilingPoint(330f).Density(1400f).Build();

        public static readonly Molecule Tributyrin = Builder().ID("tributyrin")
            .Structure(Formula.Deserialize("linear:CCCC(=O)OCC(OC(=O)CCC)COC(=O)CCC"))
            .BoilingPoint(305f).Density(1032f).MolarHeatCapacity(580f).Build();

        public static readonly Molecule Phenol = Builder().ID("phenol")
            .Structure(Formula.Deserialize("benzene:OH"))
            .BoilingPoint(181.7f).LatentHeat(46800f).Density(1070f).MolarHeatCapacity(220.9f)
            .Tag(MoleculeTag.AcutelyToxic).Tag(MoleculeTag.Smelly)
            .Build();

        public static readonly Molecule Phenolate = Builder().ID("phenolate")
            .Structure(Formula.Deserialize("benzene:O^-1")).Build();

        public static readonly Molecule Aniline = Builder().ID("aniline")
            .Structure(Formula.Deserialize("benzene:N"))
            .BoilingPoint(184.1f).LatentHeat(42440f).Density(1021.7f).MolarHeatCapacity(191.9f)
            .Tag(MoleculeTag.AcutelyToxic).Tag(MoleculeTag.Smelly)
            .Build();

        public static readonly Molecule Anilinium = Builder().ID("anilinium")
            .Structure(Formula.Deserialize("benzene:N^1")).Build();

        // The numbers of these are from Wikipedia: 2-Naphthol, Sudan I and Solvent Yellow 7
        public static readonly Molecule Naphthol = Builder().ID("2_naphthol")
            .Structure(Formula.Deserialize("linear:OC1=CC=C2C=CC=CC2=C1"))
            .BoilingPoint(285f).LatentHeat(61800f).Density(1280f).Build();

        public static readonly Molecule Naphtholate = Builder().ID("2_naphtholate")
            .Structure(Formula.Deserialize("linear:O^-1C1=CC=C2C=CC=CC2=C1")).Build();

        public static readonly Molecule BenzenediazoniumIon = Builder().ID("benzenediazonium_ion")
            .Structure(Formula.Deserialize("benzene:N^1#N")).Build();

        public static readonly Molecule HydroxyAzobenzene = Builder().ID("4_hydroxyazobenzene")
            .Structure(Formula.Deserialize("linear:OC1=CC=C(N=NC2=CC=CC=C2)C=C1"))
            .Density(1200f).Build();

        public static readonly Molecule Chlorobenzene = Builder().ID("chlorobenzene")
            .Structure(Formula.Deserialize("benzene:Cl"))
            .BoilingPoint(131.7f).LatentHeat(35190f).Density(1106f).MolarHeatCapacity(150.1f)
            .Tag(MoleculeTag.Smelly).Build();

        public static readonly Molecule Iodobenzene = Builder().ID("iodobenzene")
            .Structure(Formula.Deserialize("benzene:I"))
            .BoilingPoint(188.4f).LatentHeat(41100f).Density(1831f).MolarHeatCapacity(158.7f)
            .Tag(MoleculeTag.Smelly).Build();

        public static readonly Molecule Propylamine = Builder().ID("propylamine")
            .Structure(Formula.Deserialize("linear:CCCN"))
            .BoilingPoint(47.8f).LatentHeat(29550f).Density(717f).MolarHeatCapacity(162.5f)
            .Tag(MoleculeTag.Smelly).Build();

        public static readonly Molecule Propylammonium = Builder().ID("propylammonium")
            .Structure(Formula.Deserialize("linear:CCCN^1")).Build();

        public static readonly Molecule Propanol = Builder().ID("1_propanol")
            .Structure(Formula.Deserialize("linear:CCCO"))
            .BoilingPoint(97.2f).LatentHeat(41440f).Density(803f).MolarHeatCapacity(144f).Build();

        // It nearly does not dissolve in water, also not in a base
        public static readonly Molecule SudanI = Builder().ID("sudan_i")
            .Structure(Formula.Deserialize("linear:OC1=CC=C2C=CC=CC2=C1N=NC3=CC=CC=C3"))
            .BoilingPoint(443.7f).Density(1200f).Solid().Color(unchecked((int)0xFFE04A10)).Build();

        public static readonly Molecule BenzoicAcid = Builder().ID("benzoic_acid")
            .Structure(Formula.Deserialize("benzene:C(=O)OH"))
            .BoilingPoint(249.2f).Density(1265f).MolarHeatCapacity(146.7f)
            .Build();

        public static readonly Molecule Benzoate = Builder().ID("benzoate")
            .Structure(Formula.Deserialize("benzene:C~(~O^-0.5)O^-0.5")).Build();

        public static readonly Molecule Nitrobenzene = Builder().ID("nitrobenzene")
            .Structure(Formula.Deserialize("benzene:N^1(=O)O^-1"))
            .BoilingPoint(210.9f).Density(1199f).MolarHeatCapacity(185.8f)
            .Tag(MoleculeTag.AcutelyToxic).Tag(MoleculeTag.Smelly)
            .Build();

        public static readonly Molecule Bromobenzene = Builder().ID("bromobenzene")
            .Structure(Formula.Deserialize("benzene:Br"))
            .BoilingPoint(156f).Density(1495f).MolarHeatCapacity(154.3f)
            .Tag(MoleculeTag.Smelly)
            .Build();

        public static readonly Molecule BenzenesulfonicAcid = Builder().ID("benzenesulfonic_acid")
            .Structure(Formula.Deserialize("benzene:S(=O)(=O)OH"))
            .Density(1320f)
            .Build();

        // Ions of salts

        public static readonly Molecule PotassiumIon = Builder().ID("potassium_ion")
            .Structure(Formula.Deserialize("linear:K^1")).Density(900.0F).Build();

        public static readonly Molecule MagnesiumIon = Builder().ID("magnesium_ion")
            .Structure(Formula.Deserialize("linear:Mg^2")).Density(900.0F).Build();

        public static readonly Molecule CalciumIon = Builder().ID("calcium_ion")
            .Structure(Formula.Deserialize("linear:Ca^2")).Density(900.0F).Build();

        public static readonly Molecule BariumIon = Builder().ID("barium_ion")
            .Structure(Formula.Deserialize("linear:Ba^2")).Density(900.0F).Build();

        public static readonly Molecule SilverIon = Builder().ID("silver_ion")
            .Structure(Formula.Deserialize("linear:Ag^1")).Density(900.0F).Build();

        // Metal ions that hold ammonia
        public static readonly Molecule TetraamminecopperIon = Builder().ID("tetraamminecopper_II_ion")
            .Structure(Formula.Deserialize("linear:N^1Cu^-2(N^1)(N^1)N^1")).MolarHeatCapacity(420F)
            .Color(unchecked((int)0xF0140A9C)).Build();

        public static readonly Molecule DiamminesilverIon = Builder().ID("diamminesilver_ion")
            .Structure(Formula.Deserialize("linear:N^1Ag^-1N^1")).MolarHeatCapacity(260F).Build();

        public static readonly Molecule ZincIon = Builder().ID("zinc_ion")
            .Structure(Formula.Deserialize("linear:Zn^2")).Density(900.0F).Build();

        public static readonly Molecule AluminumIon = Builder().ID("aluminum_ion")
            .Structure(Formula.Deserialize("linear:Al^3")).Density(900.0F).Build();

        public static readonly Molecule NickelIon = Builder().ID("nickel_II_ion")
            .Structure(Formula.Deserialize("linear:Ni^2")).Density(900.0F)
            .Color(unchecked((int)0x8050C070)).Build();

        public static readonly Molecule TetraamminezincIon = Builder().ID("tetraamminezinc_ion")
            .Structure(Formula.Deserialize("linear:N^1Zn^-2(N^1)(N^1)N^1")).MolarHeatCapacity(420F).Build();

        public static readonly Molecule HexaamminenickelIon = Builder().ID("hexaamminenickel_II_ion")
            .Structure(Formula.Deserialize("linear:N^1Ni^-4(N^1)(N^1)(N^1)(N^1)N^1")).MolarHeatCapacity(580F)
            .Color(unchecked((int)0xB05A5AD0)).Build();

        // Metal ions that hold hydroxide
        public static readonly Molecule Zincate = Builder().ID("zincate")
            .Structure(Formula.Deserialize("linear:OZn^-2(O)(O)O")).MolarHeatCapacity(300F).Build();

        public static readonly Molecule Aluminate = Builder().ID("aluminate")
            .Structure(Formula.Deserialize("linear:OAl^-1(O)(O)O")).MolarHeatCapacity(300F).Build();

        public static readonly Molecule Iron2Ion = Builder().ID("iron_II_ion")
            .Structure(Formula.Deserialize("linear:Fe^2")).Density(900.0F)
            .Color(unchecked((int)0x60B8E0B0)).Build();

        public static readonly Molecule Iron3Ion = Builder().ID("iron_III_ion")
            .Structure(Formula.Deserialize("linear:Fe^3")).Density(900.0F)
            .Color(unchecked((int)0xA0D08A28)).Build();

        public static readonly Molecule Carbonate = Builder().ID("carbonate")
            .Structure(Formula.Deserialize("linear:O^-1C(=O)O^-1")).Build();

        public static readonly Molecule Hydrogencarbonate = Builder().ID("hydrogencarbonate")
            .Structure(Formula.Deserialize("linear:OC(=O)O^-1")).Build();

        public static readonly Molecule LithiumIon = Builder().ID("lithium_ion")
            .Structure(Formula.Deserialize("linear:Li^1")).Density(900.0F).Build();

        public static readonly Molecule StrontiumIon = Builder().ID("strontium_ion")
            .Structure(Formula.Deserialize("linear:Sr^2")).Density(900.0F).Build();

        public static readonly Molecule Nitrite = Builder().ID("nitrite")
            .Structure(Formula.Deserialize("linear:O=NO^-1")).Build();

        //Note: it is only known in water
        public static readonly Molecule NitrousAcid = Builder().ID("nitrous_acid")
            .Structure(Formula.Deserialize("linear:ON=O")).BoilingPoint(100f).Color(unchecked((int)0x30A8D8F0)).Build();

        public static readonly Molecule Chlorate = Builder().ID("chlorate")
            .Structure(Formula.Deserialize("linear:O=Cl(=O)O^-1")).Build();

        // Water turns these into hydroxide at once, so they are only in solids

        public static readonly Molecule Manganese4Ion = Builder().ID("manganese_IV_ion")
            .Structure(Formula.Deserialize("linear:Mn^4")).Density(900.0F).Build();

        public static readonly Molecule Oxide = Builder().ID("oxide")
            .Structure(Formula.Deserialize("linear:O^-2")).Build();

        public static readonly Molecule Peroxide = Builder().ID("peroxide")
            .Structure(Formula.Deserialize("linear:O^-1O^-1")).Build();

        // Metals

        public static readonly Molecule Magnesium = Builder().ID("magnesium")
            .Structure(Formula.Deserialize("linear:Mg")).Build();

        public static readonly Molecule Zinc = Builder().ID("zinc")
            .Structure(Formula.Deserialize("linear:Zn")).Build();

        public static readonly Molecule Iron = Builder().ID("iron")
            .Structure(Formula.Deserialize("linear:Fe")).Build();

        public static readonly Molecule Silver = Builder().ID("silver")
            .Structure(Formula.Deserialize("linear:Ag")).Build();

        public static readonly Molecule Aluminum = Builder().ID("aluminum")
            .Structure(Formula.Deserialize("linear:Al")).Build();

        public static readonly Molecule Nickel = Builder().ID("nickel")
            .Structure(Formula.Deserialize("linear:Ni")).Build();

        // Salts that dissolve, in grams for 100 ml of water, without the water of the crystals

        public static readonly Molecule SodiumChloride = Builder().ID("sodium_chloride")
            .Structure(Formula.Deserialize("linear:Na^1.Cl^-1")).Density(2165f)
            .Solubility(35.9).SolubilityAt((0, 35.65), (60, 37.04), (100, 38.99)).Build();

        public static readonly Molecule PotassiumChloride = Builder().ID("potassium_chloride")
            .Structure(Formula.Deserialize("linear:K^1.Cl^-1")).Density(1984f)
            .Solubility(35.5).SolubilityAt((0, 28), (60, 45.8), (100, 56.3)).Build();

        public static readonly Molecule PotassiumNitrate = Builder().ID("potassium_nitrate")
            .Structure(Formula.Deserialize("linear:K^1.O^-1N^1(=O)O^-1")).Density(2109f)
            .Solubility(38.3).SolubilityAt((0, 13.3), (40, 63.9), (60, 110), (100, 246)).Build();

        //Note: the numbers are from https://en.wikipedia.org/wiki/Sodium_nitrite
        public static readonly Molecule SodiumNitrite = Builder().ID("sodium_nitrite")
            .Structure(Formula.Deserialize("linear:Na^1.O=NO^-1")).Density(2168f).Color(unchecked((int)0xFFFBF8E8))
            .Solubility(84.8).SolubilityAt((0, 71.4), (100, 160)).Build();

        public static readonly Molecule SodiumHydroxide = Builder().ID("sodium_hydroxide")
            .Structure(Formula.Deserialize("linear:Na^1.O^-1")).Density(2130f)
            .Solubility(100).SolubilityAt((10, 98), (60, 174)).Build();

        public static readonly Molecule SodiumCarbonate = Builder().ID("sodium_carbonate")
            .Structure(Formula.Deserialize("linear:Na^1.Na^1.O^-1C(=O)O^-1")).Density(2540f)
            .Solubility(30.7).SolubilityAt((0, 7), (40, 49), (100, 45.5)).Build();

        public static readonly Molecule CopperSulfate = Builder().ID("copper_II_sulfate")
            .Structure(Formula.Deserialize("linear:Cu^2.O^-1S(=O)(=O)O^-1")).Density(3600f)
            .Solubility(22).SolubilityAt((0, 14.8), (60, 39.5), (100, 72.9)).Color(unchecked((int)0xFFC8DCE8)).Build();

        public static readonly Molecule ZincSulfate = Builder().ID("zinc_sulfate")
            .Structure(Formula.Deserialize("linear:Zn^2.O^-1S(=O)(=O)O^-1")).Density(3540f)
            .Solubility(57.7).SolubilityAt((0, 41.6), (60, 75.4), (100, 60.5)).Build();

        public static readonly Molecule SilverNitrate = Builder().ID("silver_nitrate")
            .Structure(Formula.Deserialize("linear:Ag^1.O^-1N^1(=O)O^-1")).Density(4350f)
            .Solubility(256).SolubilityAt((0, 122), (60, 440), (100, 733)).Build();

        public static readonly Molecule CalciumChloride = Builder().ID("calcium_chloride")
            .Structure(Formula.Deserialize("linear:Ca^2.Cl^-1.Cl^-1")).Density(2150f)
            .Solubility(81.1).SolubilityAt((0, 59.5), (60, 137), (100, 159)).Build();

        public static readonly Molecule BariumChloride = Builder().ID("barium_chloride")
            .Structure(Formula.Deserialize("linear:Ba^2.Cl^-1.Cl^-1")).Density(3856f)
            .Solubility(37).SolubilityAt((0, 31.2), (60, 46.2), (100, 59.4)).Build();

        public static readonly Molecule IronTrichloride = Builder().ID("iron_III_chloride")
            .Structure(Formula.Deserialize("linear:Fe^3.Cl^-1.Cl^-1.Cl^-1")).Density(2900f)
            .Solubility(91.2).SolubilityAt((0, 74.4), (30, 107)).Color(unchecked((int)0xFF5A4A1E)).Build();

        public static readonly Molecule CopperSulfatePentahydrate = Builder().ID("copper_II_sulfate_pentahydrate")
            .Structure(Formula.Deserialize("linear:Cu^2.O^-1S(=O)(=O)O^-1.HOH.HOH.HOH.HOH.HOH")).Density(2286f)
            .Solubility(34.4).SolubilityAt((0, 23.2), (60, 61.8), (100, 114)).Color(unchecked((int)0xFF2878D8)).Build();

        public static readonly Molecule SodiumHydrogencarbonate = Builder().ID("sodium_hydrogencarbonate")
            .Structure(Formula.Deserialize("linear:Na^1.OC(=O)O^-1")).Density(2200f)
            .Solubility(10.3).SolubilityAt((0, 6.9), (40, 12.7), (60, 16.4)).Build();

        public static readonly Molecule LithiumChloride = Builder().ID("lithium_chloride")
            .Structure(Formula.Deserialize("linear:Li^1.Cl^-1")).Density(2070f)
            .Solubility(84.5).SolubilityAt((0, 69.2), (60, 98.4), (100, 128)).Build();

        public static readonly Molecule StrontiumChloride = Builder().ID("strontium_chloride")
            .Structure(Formula.Deserialize("linear:Sr^2.Cl^-1.Cl^-1")).Density(3052f)
            .Solubility(54.7).SolubilityAt((0, 43.5), (60, 81.8), (100, 101)).Build();

        //Note: how well the next ones dissolve is in MeasuredSolubilities

        public static readonly Molecule AluminumSulfate = Builder().ID("aluminum_sulfate")
            .Structure(Formula.Deserialize("linear:Al^3.Al^3.O^-1S(=O)(=O)O^-1.O^-1S(=O)(=O)O^-1.O^-1S(=O)(=O)O^-1")).Density(2672f).Build();

        public static readonly Molecule AluminumTrichloride = Builder().ID("aluminum_chloride")
            .Structure(Formula.Deserialize("linear:Al^3.Cl^-1.Cl^-1.Cl^-1")).Density(2480f).Build();

        public static readonly Molecule NickelSulfate = Builder().ID("nickel_II_sulfate")
            .Structure(Formula.Deserialize("linear:Ni^2.O^-1S(=O)(=O)O^-1")).Density(4010f).Build();

        public static readonly Molecule PotassiumBromide = Builder().ID("potassium_bromide")
            .Structure(Formula.Deserialize("linear:K^1.Br^-1")).Density(2740f).Build();

        //Note: bleach, once it is dissolved. The dry salt breaks down in reality, so there is no jar of it. It is only known how
        //well it dissolves at 0 degrees
        public static readonly Molecule SodiumHypochlorite = Builder().ID("sodium_hypochlorite")
            .Structure(Formula.Deserialize("linear:Na^1.ClO^-1")).Solubility(29.3).Build();

        public static readonly Molecule PotassiumIodide = Builder().ID("potassium_iodide")
            .Structure(Formula.Deserialize("linear:K^1.I^-1")).Density(3120f).Build();

        public static readonly Molecule PotassiumPermanganate = Builder().ID("potassium_permanganate")
            .Structure(Formula.Deserialize("linear:K^1.O=Mn(=O)(=O)O^-1")).Density(2703f)
            .Solubility(7.6).SolubilityAt((0, 2.83), (40, 12.6), (60, 22.1)).Color(unchecked((int)0xFF3A1038)).Build();

        public static readonly Molecule PotassiumDichromate = Builder().ID("potassium_dichromate")
            .Structure(Formula.Deserialize("linear:K^1.K^1.O^-1Cr(=O)(=O)OCr(=O)(=O)O^-1")).Density(2676f)
            .Solubility(15).SolubilityAt((0, 4.7), (40, 26.3), (60, 45.6)).Color(unchecked((int)0xFFE85A10)).Build();

        public static readonly Molecule SodiumThiosulfate = Builder().ID("sodium_thiosulfate")
            .Structure(Formula.Deserialize("linear:Na^1.Na^1.O^-1S(=S)(=O)O^-1")).Density(1667f)
            .Solubility(76).SolubilityAt((0, 50.2), (40, 104)).Build();

        public static readonly Molecule PotassiumManganate = Builder().ID("potassium_manganate")
            .Structure(Formula.Deserialize("linear:K^1.K^1.O^-1Mn(=O)(=O)O^-1")).Density(2780f)
            .Color(unchecked((int)0xFF104828)).Build();

        public static readonly Molecule PotassiumThiocyanate = Builder().ID("potassium_thiocyanate")
            .Structure(Formula.Deserialize("linear:K^1.N^-1=C=S")).Density(1886f).Solubility(217).Build();

        // Rochelle salt
        public static readonly Molecule PotassiumSodiumTartrate = Builder().ID("potassium_sodium_tartrate")
            .Structure(Formula.Deserialize("linear:K^1.Na^1.O^-1C(=O)C(O)C(O)C(=O)O^-1.HOH.HOH.HOH.HOH")).Density(1790f)
            .Solubility(66).SolubilityAt((0, 26)).Build();

        public static readonly Molecule SodiumSulfide = Builder().ID("sodium_sulfide")
            .Structure(Formula.Deserialize("linear:Na^1.Na^1.S^-2")).Density(1856f).Solubility(18.6)
            .Color(unchecked((int)0xFFF0E4B8)).Build();

        public static readonly Molecule LeadNitrate = Builder().ID("lead_II_nitrate")
            .Structure(Formula.Deserialize("linear:Pb^2.O^-1N^1(=O)O^-1.O^-1N^1(=O)O^-1")).Density(4530f).Build();

        public static readonly Molecule ChromiumTrichloride = Builder().ID("chromium_III_chloride")
            .Structure(Formula.Deserialize("linear:Cr^3.Cl^-1.Cl^-1.Cl^-1")).Density(2870f).Solubility(58.5).Build();

        public static readonly Molecule AmmoniumChloride = Builder().ID("ammonium_chloride")
            .Structure(Formula.Deserialize("linear:N^1.Cl^-1")).Density(1519f).Build();

        //Note: the solubilities of these two are handbook values that were not looked up again
        public static readonly Molecule AmmoniumNitrate = Builder().ID("ammonium_nitrate")
            .Structure(Formula.Deserialize("linear:N^1.O^-1N^1(=O)O^-1")).Density(1725f).Solubility(192).Build();

        public static readonly Molecule AmmoniumDichromate = Builder().ID("ammonium_dichromate")
            .Structure(Formula.Deserialize("linear:N^1.N^1.O^-1Cr(=O)(=O)OCr(=O)(=O)O^-1")).Density(2115f)
            .Solubility(35.6f).Color(unchecked((int)0xFFF06A10)).Build();

        // Salts that nearly do not dissolve

        public static readonly Molecule IronSulfide = Builder().ID("iron_II_sulfide")
            .Structure(Formula.Deserialize("linear:Fe^2.S^-2")).Density(4840f).Build();

        public static readonly Molecule LeadIodide = Builder().ID("lead_II_iodide")
            .Structure(Formula.Deserialize("linear:Pb^2.I^-1.I^-1")).Density(6160f).Color(unchecked((int)0xFFF4C814)).Build();

        public static readonly Molecule ChromiumTrihydroxide = Builder().ID("chromium_III_hydroxide")
            .Structure(Formula.Deserialize("linear:Cr^3.O^-1.O^-1.O^-1")).Density(3110f)
            .SolubilityProduct(6.7E-31).Color(unchecked((int)0xFF7C9A84)).Build();

        // The products of their solubility are from minteq.v4.dat of PHREEQC, 10^-6.73 and 10^-8.3
        public static readonly Molecule Copper1Chloride = Builder().ID("copper_I_chloride")
            .Structure(Formula.Deserialize("linear:Cu^1.Cl^-1")).Density(4140f)
            .SolubilityProduct(1.9E-7).Color(unchecked((int)0xFFF1F3EA)).Build();

        public static readonly Molecule Copper1Bromide = Builder().ID("copper_I_bromide")
            .Structure(Formula.Deserialize("linear:Cu^1.Br^-1")).Density(4980f)
            .SolubilityProduct(5E-9).Color(unchecked((int)0xFFF0EFDC)).Build();

        public static readonly Molecule CopperIodide = Builder().ID("copper_I_iodide")
            .Structure(Formula.Deserialize("linear:Cu^1.I^-1")).Density(5670f)
            .SolubilityProduct(1.3E-12).Color(unchecked((int)0xFFF2EAE0)).Build();

        public static readonly Molecule SilverChloride = Builder().ID("silver_chloride")
            .Structure(Formula.Deserialize("linear:Ag^1.Cl^-1")).Density(5560f)
            .SolubilityProduct(1.8E-10).Build();

        public static readonly Molecule SilverBromide = Builder().ID("silver_bromide")
            .Structure(Formula.Deserialize("linear:Ag^1.Br^-1")).Density(6473f)
            .SolubilityProduct(5.4E-13).Color(unchecked((int)0xFFF0ECC0)).Build();

        public static readonly Molecule BariumSulfate = Builder().ID("barium_sulfate")
            .Structure(Formula.Deserialize("linear:Ba^2.O^-1S(=O)(=O)O^-1")).Density(4490f)
            .SolubilityProduct(1.1E-10).Build();

        public static readonly Molecule CalciumCarbonate = Builder().ID("calcium_carbonate")
            .Structure(Formula.Deserialize("linear:Ca^2.O^-1C(=O)O^-1")).Density(2711f)
            .SolubilityProduct(3.4E-9).Build();

        public static readonly Molecule MagnesiumHydroxide = Builder().ID("magnesium_hydroxide")
            .Structure(Formula.Deserialize("linear:Mg^2.O^-1.O^-1")).Density(2345f)
            .SolubilityProduct(5.6E-12).Build();

        public static readonly Molecule CalciumHydroxide = Builder().ID("calcium_hydroxide")
            .Structure(Formula.Deserialize("linear:Ca^2.O^-1.O^-1")).Density(2211f)
            .Solubility(0.167).SolubilityAt((0, 0.189), (40, 0.141), (60, 0.121), (80, 0.086), (100, 0.068)).Build();

        public static readonly Molecule CopperHydroxide = Builder().ID("copper_II_hydroxide")
            .Structure(Formula.Deserialize("linear:Cu^2.O^-1.O^-1")).Density(3368f)
            .SolubilityProduct(2.2E-20).Color(unchecked((int)0xFF58A8D8)).Build();

        public static readonly Molecule IronTrihydroxide = Builder().ID("iron_III_hydroxide")
            .Structure(Formula.Deserialize("linear:Fe^3.O^-1.O^-1.O^-1")).Density(4250f)
            .SolubilityProduct(2.8E-39).Color(unchecked((int)0xFFA0501E)).Build();

        //Note: the same as the solid above, but another formula, as nothing else tells them apart
        public static readonly Molecule IronHydroxideColloid = Builder().ID("iron_III_hydroxide_colloid")
            .Structure(Formula.Deserialize("linear:OFe(O)O")).Density(4250f).MolarHeatCapacity(100f).Colloid()
            .Color(unchecked((int)0xF0801E0A)).ColorStrength(15).Build();

        public static readonly Molecule CopperCarbonate = Builder().ID("copper_II_carbonate")
            .Structure(Formula.Deserialize("linear:Cu^2.O^-1C(=O)O^-1")).Density(3900f)
            .SolubilityProduct(1.4E-10).Color(unchecked((int)0xFF5FB58A)).Build();

        //Note: its crystals are rings of eight atoms, but equations count single ones
        public static readonly Molecule Sulfur = Builder().ID("sulfur")
            .Structure(Formula.Deserialize("linear:S**")).BoilingPoint(444.6f).Density(2070f).MolarHeatCapacity(22.6f).Solid()
            .Color(unchecked((int)0xFFF4E23A)).Build();

        // Pure carbon as a powder
        public static readonly Molecule Charcoal = Builder().ID("charcoal")
            .Structure(Formula.Deserialize("linear:C****")).BoilingPoint(3642f).Density(1900f).MolarHeatCapacity(8.5f).Solid()
            .Color(unchecked((int)0xFF1C1A1A)).Build();

        // Yellow crystals that are not made of ions
        public static readonly Molecule Iodoform = Builder().ID("iodoform")
            .Structure(Formula.Deserialize("linear:IC(I)I")).BoilingPoint(218f).Density(4008f).Solid()
            .Color(unchecked((int)0xFFF2E03C)).Tag(MoleculeTag.Smelly).Build();

        public static readonly Molecule Chloroform = Builder().ID("chloroform")
            .Structure(Formula.Deserialize("linear:ClC(Cl)Cl")).BoilingPoint(61.2f).LatentHeat(29240f).Density(1489f).MolarHeatCapacity(114f)
            .Tag(MoleculeTag.Smelly).Build();

        // Oxides

        //Note: no acid gives the free ion, so the product is only so small that nothing dissolves
        public static readonly Molecule ManganeseDioxide = Builder().ID("manganese_IV_oxide")
            .Structure(Formula.Deserialize("linear:Mn^4.O^-2.O^-2")).Density(5026f).SolubilityProduct(1E-80)
            .Color(unchecked((int)0xFF30221A)).Build();

        public static readonly Molecule Copper1Oxide = Builder().ID("copper_I_oxide")
            .Structure(Formula.Deserialize("linear:Cu^1.Cu^1.O^-2")).Density(6000f)
            .Color(unchecked((int)0xFFB03C1E)).Build();

        public static readonly Molecule MagnesiumOxide = Builder().ID("magnesium_oxide")
            .Structure(Formula.Deserialize("linear:Mg^2.O^-2")).Density(3600f).Build();

        public static readonly Molecule CalciumOxide = Builder().ID("calcium_oxide")
            .Structure(Formula.Deserialize("linear:Ca^2.O^-2")).Density(3340f).Build();

        public static readonly Molecule ZincOxide = Builder().ID("zinc_oxide")
            .Structure(Formula.Deserialize("linear:Zn^2.O^-2")).Density(5600f).Build();

        public static readonly Molecule CopperOxide = Builder().ID("copper_II_oxide")
            .Structure(Formula.Deserialize("linear:Cu^2.O^-2")).Density(6315f)
            .Color(unchecked((int)0xFF282828)).Build();

        public static readonly Molecule IronTrioxide = Builder().ID("iron_III_oxide")
            .Structure(Formula.Deserialize("linear:Fe^3.Fe^3.O^-2.O^-2.O^-2")).Density(5250f)
            .Color(unchecked((int)0xFF96321E)).Build();

        public static readonly Molecule ChromiumTrioxide = Builder().ID("chromium_III_oxide")
            .Structure(Formula.Deserialize("linear:Cr^3.Cr^3.O^-2.O^-2.O^-2")).Density(5220f)
            .Color(unchecked((int)0xFF4A7A45)).Build();

        public static readonly Molecule Magnetite = Builder().ID("iron_II_III_oxide")
            .Structure(Formula.Deserialize("linear:Fe^2.Fe^3.Fe^3.O^-2.O^-2.O^-2.O^-2")).Density(5170f)
            .Color(unchecked((int)0xFF302E30)).Build();

        public static readonly Molecule SodiumPeroxide = Builder().ID("sodium_peroxide")
            .Structure(Formula.Deserialize("linear:Na^1.Na^1.O^-1O^-1")).Density(2805f)
            .Color(unchecked((int)0xFFF4EEC0)).Build();
    }
}