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

        public static readonly Molecule Water = Builder().ID("water")
            .Structure(Formula.Deserialize("linear:HOH")).BoilingPoint(100.0F).Density(1000.0F)
            .SpecificHeatCapacity(4160.0F).Tag(MoleculeTag.Solvent)
            .Build();

        public static readonly Molecule Proton = Builder().ID("proton")
            .Structure(Formula.CreateNewFormula(new Atom(Element.Hydrogen, 1))).Build();

        public static readonly Molecule Hydroxide = Builder().ID("hydroxide")
            .Structure(Formula.CreateNewFormula(new Atom(Element.Hydrogen))
                .AddAtom(new Atom(Element.Oxygen, -1))).Density(900.0F).Build();

        public static readonly Molecule Oleum = Builder().ID("oleum")
            .Structure(Formula.Deserialize("linear:HOS(=O)(=O)OS(=O)(=O)OH"))
            .BoilingPoint(10.0F).Density(1820.0F).SpecificHeatCapacity(2600.0F)
            .Tag(MoleculeTag.AcutelyToxic).Build();

        public static readonly Molecule SulfuricAcid = Builder().ID("sulfuric_acid")
            .Structure(Formula.Deserialize("linear:OS(=O)(=O)O")).BoilingPoint(337.0F)
            .Density(1830.2F).MolarHeatCapacity(83.68F).Tag(MoleculeTag.AcutelyToxic)
            .Build();

        public static readonly Molecule Sodium = Builder().ID("sodium")
            .Structure(Formula.CreateNewFormula(new Atom(Element.Sodium))).Solid().Build();

        public static readonly Molecule SodiumIon = Builder().ID("sodium_ion")
            .Structure(Formula.CreateNewFormula(new Atom(Element.Sodium, 1))).Density(900.0F).Build();

        public static readonly Molecule Chloride = Builder().ID("chloride")
            .Structure(Formula.CreateNewFormula(new Atom(Element.Chlorine, -1))).Build();

        public static readonly Molecule Copper = Builder().ID("copper")
            .Structure(Formula.CreateNewFormula(new Atom(Element.Copper))).Solid().Build();

        public static readonly Molecule Copper2Ion = Builder().ID("copper_II_ion")
            .Structure(Formula.CreateNewFormula(new Atom(Element.Copper, 2))).Density(900.0F).Build();

        public static readonly Molecule Hydrogen = Builder().ID("hydrogen")
            .Structure(Formula.Deserialize("linear:HH"))
            .BoilingPointInKelvins(20.271f)
            .UnsolvableGas()
            .Density(70.85f)
            .MolarHeatCapacity(28.84f)
            .Burnable()
            .BurnColor(new Color(0.4f, 0.6f, 1.0f), 0.3f)
            .Build();

        public static readonly Molecule HydrochloricAcid = Builder().ID("hydrochloric_acid")
            .Structure(Formula.Deserialize("linear:ClH")).BoilingPoint(-85.05f)
            .Density(1490f).SpecificHeatCapacity(798.1f)
            .Tag(MoleculeTag.AcutelyToxic).Tag(MoleculeTag.OzoneDepleter)
            .Build();

        public static readonly Molecule Hydrogensulfate = Builder().ID("hydrogensulfate")
            .Structure(Formula.Deserialize("linear:O=S(=O)(OH)O^-1"))
            .Tag(MoleculeTag.AcidRain)
            .Build();

        public static readonly Molecule AceticAcid = Builder().ID("acetic_acid")
            .Structure(Formula.Deserialize("linear:CC(=O)OH"))
            .BoilingPoint(118.5f).Density(1049f).MolarHeatCapacity(123.1f)
            .Tag(MoleculeTag.Smelly).Tag(MoleculeTag.Smog)
            .Build();

        public static readonly Molecule Acetate = Builder().ID("acetate")
            .Structure(Formula.Deserialize("linear:CC~(~O^-0.5)O^-0.5"))
            .Tag(MoleculeTag.Smelly).Tag(MoleculeTag.Smog)
            .Build();

        public static readonly Molecule Ammonium = Builder()
            .ID("ammonium")
            .Structure(Formula.CreateNewFormula(new Atom(Element.Nitrogen, 1))
                .AddAtom(new Atom(Element.Hydrogen), move: false)
                .AddAtom(new Atom(Element.Hydrogen), move: false)
                .AddAtom(new Atom(Element.Hydrogen), move: false)
                .AddAtom(new Atom(Element.Hydrogen), move: false))
            .Build();
        
        public static readonly Molecule Ammonia = Builder()
            .ID("ammonia")
            .Structure(Formula.Deserialize("linear:N"))
            .BoilingPoint(-33.34f)
            .Density(900f) // Ammonium hydroxide has a density of ~0.9gcm^-3
            .MolarHeatCapacity(80f)
            .Tag(MoleculeTag.Refrigerant)
            .Tag(MoleculeTag.Smelly)
            .Build();
        
        public static readonly Molecule Sulfate = Builder().ID("sulfate")
            .Structure(Formula.CreateNewFormula(new Atom(Element.Sulfur, 2))
                .AddAtom(new Atom(Element.Oxygen, -1), move: false)
                .AddAtom(new Atom(Element.Oxygen, -1), move: false)
                .AddAtom(new Atom(Element.Oxygen, -1), move: false)
                .AddAtom(new Atom(Element.Oxygen, -1), move: false)
            ).Tag(MoleculeTag.AcidRain)
            .Build();

        public static readonly Molecule NitricAcid = Builder().ID("nitric_acid")
            .Structure(Formula.Deserialize("linear:HON^1(=O)O^-1"))
            .BoilingPoint(83f).Density(1512f).MolarHeatCapacity(109.9f)
            .Tag(MoleculeTag.AcutelyToxic).Tag(MoleculeTag.AcidRain)
            .Build();

        public static readonly Molecule Nitrate = Builder().ID("nitrate")
            .Structure(Formula.Deserialize("linear:O^-1N^1(=O)O^-1"))
            .Build();

        public static readonly Molecule Bromine = Builder().ID("bromine")
            .Structure(Formula.Deserialize("linear:BrBr"))
            .BoilingPoint(58.8f).Density(3102.8f).MolarHeatCapacity(75.7f)
            .Color(unchecked((int)0xC08C2A0F)).GasColor(new Color(0.65f, 0.25f, 0.1f))
            .Tag(MoleculeTag.AcutelyToxic).Tag(MoleculeTag.OzoneDepleter)
            .Build();

        public static readonly Molecule HydrobromicAcid = Builder().ID("hydrobromic_acid")
            .Structure(Formula.Deserialize("linear:HBr"))
            .BoilingPoint(-66.8f).Density(1490f).MolarHeatCapacity(29.1f)
            .Tag(MoleculeTag.AcutelyToxic)
            .Build();

        public static readonly Molecule Bromide = Builder().ID("bromide")
            .Structure(Formula.CreateNewFormula(new Atom(Element.Bromine, -1))).Build();

        // Always dissolved here, as it is only used as a catalyst
        public static readonly Molecule IronTribromide = Builder().ID("iron_III_bromide")
            .Structure(Formula.CreateNewFormula(new Atom(Element.Iron))
                .AddAtom(new Atom(Element.Bromine), move: false)
                .AddAtom(new Atom(Element.Bromine), move: false)
                .AddAtom(new Atom(Element.Bromine), move: false))
            .BoilingPoint(600f).Density(4500f)
            .Color(unchecked((int)0xC0782814))
            .Build();

        public static readonly Molecule Benzene = Builder().ID("benzene")
            .Structure(Formula.Deserialize("benzene:"))
            .BoilingPoint(80.1f).Density(876.5f).MolarHeatCapacity(134.8f)
            .Tag(MoleculeTag.AcutelyToxic).Tag(MoleculeTag.Solvent).Tag(MoleculeTag.Smelly)
            .Build();

        public static readonly Molecule Toluene = Builder().ID("toluene")
            .Structure(Formula.Deserialize("benzene:C"))
            .BoilingPoint(110.6f).Density(866.9f).MolarHeatCapacity(157.3f)
            .Tag(MoleculeTag.Solvent).Tag(MoleculeTag.Smelly)
            .Build();

        public static readonly Molecule Phenol = Builder().ID("phenol")
            .Structure(Formula.Deserialize("benzene:OH"))
            .BoilingPoint(181.7f).Density(1070f).MolarHeatCapacity(220.9f)
            .Tag(MoleculeTag.AcutelyToxic).Tag(MoleculeTag.Smelly)
            .Build();

        public static readonly Molecule Phenolate = Builder().ID("phenolate")
            .Structure(Formula.Deserialize("benzene:O^-1")).Build();

        public static readonly Molecule Aniline = Builder().ID("aniline")
            .Structure(Formula.Deserialize("benzene:N"))
            .BoilingPoint(184.1f).Density(1021.7f).MolarHeatCapacity(191.9f)
            .Tag(MoleculeTag.AcutelyToxic).Tag(MoleculeTag.Smelly)
            .Build();

        public static readonly Molecule Anilinium = Builder().ID("anilinium")
            .Structure(Formula.Deserialize("benzene:N^1")).Build();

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
    }
}