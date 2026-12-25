using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.client.api.core;
using com.ethnicthv.chemlab.engine.api;
using com.ethnicthv.chemlab.engine.api.element;
using com.ethnicthv.chemlab.engine.api.molecule;
using com.ethnicthv.chemlab.engine.molecule;

namespace com.ethnicthv.chemlab.client.core.game
{
    /// <summary>
    /// The names of the molecules. A salt, ion or metal that is not registered gets a name from its parts, as
    /// "Copper(II) Nitrate".
    /// </summary>
    public static class MoleculeNames
    {
        private const string KeyPrefix = "chemical.";
        private const string IonSuffix = " Ion";

        private static readonly Dictionary<string, string> Names = new()
        {
            { "water", "Water" }, { "proton", "Hydrogen Ion" }, { "hydroxide", "Hydroxide" }, { "hydrogen", "Hydrogen" },
            { "bromine", "Bromine" }, { "chlorine", "Chlorine" },
            { "hypochlorous_acid", "Hypochlorous Acid" }, { "hypochlorite", "Hypochlorite" }, { "ammonia", "Ammonia" },

            // Oxides
            { "oxygen", "Oxygen" }, { "nitric_oxide", "Nitric Oxide" }, { "nitrogen_dioxide", "Nitrogen Dioxide" },
            { "sulfur_dioxide", "Sulfur Dioxide" }, { "carbon_dioxide", "Carbon Dioxide" },

            // Acids
            { "sulfuric_acid", "Sulfuric Acid" }, { "oleum", "Oleum" }, { "hydrochloric_acid", "Hydrochloric Acid" },
            { "hydrobromic_acid", "Hydrobromic Acid" }, { "nitric_acid", "Nitric Acid" }, { "acetic_acid", "Acetic Acid" },
            { "benzoic_acid", "Benzoic Acid" }, { "benzenesulfonic_acid", "Benzenesulfonic Acid" },

            // Organic
            { "benzene", "Benzene" }, { "toluene", "Toluene" }, { "ethanol", "Ethanol" }, { "ethyl_acetate", "Ethyl Acetate" }, { "phenol", "Phenol" }, { "aniline", "Aniline" },
            { "nitrobenzene", "Nitrobenzene" }, { "bromobenzene", "Bromobenzene" },

            // Positive ions
            { "sodium_ion", "Sodium Ion" }, { "potassium_ion", "Potassium Ion" }, { "magnesium_ion", "Magnesium Ion" },
            { "calcium_ion", "Calcium Ion" }, { "barium_ion", "Barium Ion" }, { "silver_ion", "Silver Ion" },
            { "lithium_ion", "Lithium Ion" }, { "strontium_ion", "Strontium Ion" }, { "zinc_ion", "Zinc Ion" },
            { "aluminum_ion", "Aluminum Ion" }, { "nickel_II_ion", "Nickel(II) Ion" }, { "copper_I_ion", "Copper(I) Ion" }, { "copper_II_ion", "Copper(II) Ion" }, { "iron_II_ion", "Iron(II) Ion" },
            { "iron_III_ion", "Iron(III) Ion" }, { "ammonium", "Ammonium Ion" }, { "anilinium", "Anilinium Ion" },

            // Negative ions
            { "chloride", "Chloride" }, { "bromide", "Bromide" }, { "sulfate", "Sulfate" },
            { "hydrogensulfate", "Hydrogen Sulfate" }, { "nitrate", "Nitrate" }, { "nitrite", "Nitrite" }, { "nitrous_acid", "Nitrous Acid" }, { "chlorate", "Chlorate" },
            { "oxide", "Oxide" }, { "peroxide", "Peroxide" }, { "carbonate", "Carbonate" },
            { "hydrogencarbonate", "Hydrogen Carbonate" }, { "sulfite", "Sulfite" },
            { "hydrogensulfite", "Hydrogen Sulfite" },
            { "acetate", "Acetate" }, { "benzoate", "Benzoate" }, { "phenolate", "Phenolate" },

            // Complexes
            { "tetraamminecopper_II_ion", "Tetraamminecopper(II) Ion" }, { "diamminesilver_ion", "Diamminesilver Ion" },
            { "tetraamminezinc_ion", "Tetraamminezinc Ion" }, { "hexaamminenickel_II_ion", "Hexaamminenickel(II) Ion" },
            { "zincate", "Zincate" }, { "aluminate", "Aluminate" },

            // Metals
            { "sodium", "Sodium" }, { "magnesium", "Magnesium" }, { "zinc", "Zinc" }, { "iron", "Iron" },
            { "copper", "Copper" }, { "silver", "Silver" }, { "aluminum", "Aluminum" }, { "nickel", "Nickel" },

            // Salts
            { "sodium_chloride", "Sodium Chloride" }, { "potassium_chloride", "Potassium Chloride" },
            { "potassium_nitrate", "Potassium Nitrate" }, { "sodium_nitrite", "Sodium Nitrite" }, { "iron_II_nitrosyl_ion", "Iron(II) Nitrosyl Ion" },
            { "2_naphthol", "2-Naphthol" }, { "2_naphtholate", "2-Naphtholate" }, { "benzenediazonium_ion", "Benzenediazonium Ion" },
            { "4_hydroxyazobenzene", "4-Hydroxyazobenzene" }, { "sudan_i", "Sudan I" }, { "sodium_hydroxide", "Sodium Hydroxide" },
            { "sodium_carbonate", "Sodium Carbonate" }, { "copper_II_sulfate", "Copper(II) Sulfate" },
            { "zinc_sulfate", "Zinc Sulfate" }, { "silver_nitrate", "Silver Nitrate" },
            { "calcium_chloride", "Calcium Chloride" }, { "barium_chloride", "Barium Chloride" },
            { "iron_III_chloride", "Iron(III) Chloride" }, { "iron_III_bromide", "Iron(III) Bromide" },
            { "silver_chloride", "Silver Chloride" }, { "silver_bromide", "Silver Bromide" },
            { "barium_sulfate", "Barium Sulfate" }, { "calcium_carbonate", "Calcium Carbonate" },
            { "calcium_hydroxide", "Calcium Hydroxide" },
            { "magnesium_hydroxide", "Magnesium Hydroxide" }, { "copper_II_hydroxide", "Copper(II) Hydroxide" },
            { "iron_III_hydroxide", "Iron(III) Hydroxide" },
            { "iron_III_hydroxide_colloid", "Colloidal Iron(III) Hydroxide" }, { "copper_II_carbonate", "Copper(II) Carbonate" },
            { "copper_II_sulfate_pentahydrate", "Copper(II) Sulfate Pentahydrate" },
            { "sodium_hydrogencarbonate", "Sodium Hydrogen Carbonate" }, { "lithium_chloride", "Lithium Chloride" },
            { "strontium_chloride", "Strontium Chloride" }, { "magnesium_oxide", "Magnesium Oxide" },
            { "calcium_oxide", "Calcium Oxide" }, { "zinc_oxide", "Zinc Oxide" }, { "copper_II_oxide", "Copper(II) Oxide" },
            { "iron_III_oxide", "Iron(III) Oxide" }, { "iron_II_III_oxide", "Iron(II,III) Oxide" },
            { "sodium_peroxide", "Sodium Peroxide" }, { "aluminum_sulfate", "Aluminum Sulfate" },
            { "aluminum_chloride", "Aluminum Chloride" }, { "nickel_II_sulfate", "Nickel(II) Sulfate" },
            { "potassium_bromide", "Potassium Bromide" }, { "sodium_hypochlorite", "Sodium Hypochlorite" },

            // Iodine, oxidants and organic substances
            { "iodine", "Iodine" }, { "iodide", "Iodide" }, { "triiodide", "Triiodide" }, { "iodate", "Iodate" },
            { "bromate", "Bromate" }, { "permanganate", "Permanganate" }, { "chromate", "Chromate" },
            { "dichromate", "Dichromate" }, { "manganese_II_ion", "Manganese(II) Ion" },
            { "chromium_III_ion", "Chromium(III) Ion" }, { "thiosulfate", "Thiosulfate" },
            { "tetrathionate", "Tetrathionate" }, { "methanol", "Methanol" }, { "isopropanol", "Isopropanol" },
            { "tert_butanol", "tert-Butanol" }, { "glycerol", "Glycerol" }, { "acetaldehyde", "Acetaldehyde" },
            { "propanal", "Propanal" }, { "acetone", "Acetone" }, { "hexane", "Hexane" }, { "cyclohexene", "Cyclohexene" },
            { "ethylene", "Ethylene" }, { "acetylene", "Acetylene" }, { "bromoethane", "Bromoethane" },
            { "tert_butyl_chloride", "tert-Butyl Chloride" }, { "acetic_anhydride", "Acetic Anhydride" },
            { "acetyl_chloride", "Acetyl Chloride" }, { "acetamide", "Acetamide" }, { "salicylic_acid", "Salicylic Acid" },
            { "aspirin", "Aspirin" }, { "tributyrin", "Tributyrin" }, { "potassium_iodide", "Potassium Iodide" },
            { "potassium_permanganate", "Potassium Permanganate" }, { "potassium_dichromate", "Potassium Dichromate" },
            { "sodium_thiosulfate", "Sodium Thiosulfate" }, { "copper_I_iodide", "Copper(I) Iodide" },
            { "copper_I_chloride", "Copper(I) Chloride" }, { "copper_I_bromide", "Copper(I) Bromide" },
            { "dichlorocuprate_I_ion", "Dichlorocuprate(I) Ion" }, { "dibromocuprate_I_ion", "Dibromocuprate(I) Ion" },
            { "chlorobenzene", "Chlorobenzene" }, { "iodobenzene", "Iodobenzene" }, { "1_propanol", "1-Propanol" },
            { "propylamine", "Propylamine" }, { "propylammonium", "Propylammonium" },

            // Peroxide, manganese, sulfides and complexes
            { "hydrogen_peroxide", "Hydrogen Peroxide" }, { "hydroperoxide", "Hydroperoxide" }, { "hypoiodite", "Hypoiodite" },
            { "manganate", "Manganate" }, { "manganese_IV_ion", "Manganese(IV) Ion" }, { "manganese_IV_oxide", "Manganese(IV) Oxide" },
            { "potassium_manganate", "Potassium Manganate" }, { "hydrogen_sulfide", "Hydrogen Sulfide" },
            { "hydrogensulfide", "Hydrogen Sulfide Ion" }, { "sulfide", "Sulfide" }, { "sodium_sulfide", "Sodium Sulfide" },
            { "iron_II_sulfide", "Iron(II) Sulfide" }, { "lead_II_ion", "Lead(II) Ion" }, { "lead_II_nitrate", "Lead(II) Nitrate" },
            { "lead_II_iodide", "Lead(II) Iodide" }, { "chromite", "Chromite" }, { "plumbite", "Plumbite" },
            { "chromium_III_chloride", "Chromium(III) Chloride" }, { "chromium_III_hydroxide", "Chromium(III) Hydroxide" },
            { "thiocyanate", "Thiocyanate" }, { "iron_III_thiocyanate_ion", "Iron(III) Thiocyanate Ion" },
            { "carbon_monoxide", "Carbon Monoxide" }, { "nitrogen", "Nitrogen" }, { "nitrous_oxide", "Nitrous Oxide" },
            { "ammonium_nitrate", "Ammonium Nitrate" }, { "ammonium_dichromate", "Ammonium Dichromate" },
            { "chromium_III_oxide", "Chromium(III) Oxide" },
            { "iron_III_hydroxide_ion", "Iron(III) Hydroxide Ion" }, { "aluminum_hydroxide_ion", "Aluminum Hydroxide Ion" },
            { "chromium_III_hydroxide_ion", "Chromium(III) Hydroxide Ion" },
            { "silver_thiosulfate_ion", "Silver Thiosulfate Ion" }, { "tartrate", "Tartrate" },
            { "copper_II_tartrate_ion", "Copper(II) Tartrate Ion" }, { "potassium_sodium_tartrate", "Potassium Sodium Tartrate" },
            { "potassium_thiocyanate", "Potassium Thiocyanate" }, { "ammonium_chloride", "Ammonium Chloride" },
            { "copper_I_oxide", "Copper(I) Oxide" }, { "iodoform", "Iodoform" }, { "sulfur", "Sulfur" }, { "charcoal", "Charcoal (Carbon)" }, { "chloroform", "Chloroform" }
        };

        // Of single atoms with a negative charge
        private static readonly Dictionary<Element, string> NegativeIons = new()
        {
            { Element.Fluorine, "Fluoride" }, { Element.Chlorine, "Chloride" }, { Element.Bromine, "Bromide" },
            { Element.Iodine, "Iodide" }, { Element.Oxygen, "Oxide" }, { Element.Sulfur, "Sulfide" },
            { Element.Nitrogen, "Nitride" }
        };

        // Metals that always have the same charge, so that it is not written
        private static readonly HashSet<Element> SingleChargeMetals = new()
        {
            Element.Lithium, Element.Sodium, Element.Potassium, Element.Rubidium, Element.Cesium, Element.Beryllium,
            Element.Magnesium, Element.Calcium, Element.Strontium, Element.Barium, Element.Aluminum, Element.Zinc,
            Element.Cadmium, Element.Silver
        };

        private static readonly string[] RomanNumbers = { "", "I", "II", "III", "IV", "V", "VI", "VII", "VIII" };

        private static readonly string[] Prefixes =
            { "", "Mono", "Di", "Tri", "Tetra", "Penta", "Hexa", "Hepta", "Octa", "Nona", "Deca" };

        /// <summary>
        /// Add the names that the translator does not have yet.
        /// </summary>
        /// <summary> The name that the player gives a new substance. It stays when the laboratory starts again, as the substance does </summary>
        public static void Add(ITranslator translator, Molecule molecule, string name)
        {
            Names[molecule.GetFullID()] = name;
            translator.AddTranslation(molecule.GetTranslationKey(false), name);
        }

        public static void AddTo(ITranslator translator)
        {
            foreach (var (id, name) in Names)
            {
                if (!translator.HasTranslation(KeyPrefix + id)) translator.AddTranslation(KeyPrefix + id, name);
            }
        }

        public static string Get(ITranslator translator, IMolecule molecule)
        {
            var key = molecule.GetTranslationKey(false);
            if (translator.HasTranslation(key)) return translator.Translate(key);

            var name = molecule is Molecule substance ? FindName(translator, substance) : null;
            return name ?? molecule.GetSerlializedMolecularFormula(true, true);
        }

        private static string FindName(ITranslator translator, Molecule molecule)
        {
            if (molecule.IsSalt) return FindSaltName(translator, molecule);

            var atoms = molecule.GetAtoms();
            if (atoms.Count != 1) return null;

            var element = atoms[0].GetElement();
            var charge = molecule.GetCharge();
            if (charge < 0) return NegativeIons.GetValueOrDefault(element);

            var metal = atoms[0].GetProperty();
            if (metal.Group != ElementGroup.Metals) return null;
            if (charge == 0) return metal.Name;
            var number = SingleChargeMetals.Contains(element) || charge >= RomanNumbers.Length ? "" : "(" + RomanNumbers[charge] + ")";
            return metal.Name + number + IonSuffix;
        }

        private static string FindSaltName(ITranslator translator, Molecule salt)
        {
            var names = new List<string>();
            foreach (var (part, count) in salt.Ions.OrderBy(entry => entry.Ion.GetCharge() > 0 ? 0 : entry.Ion.IsIon() ? 1 : 2))
            {
                if (part == Molecules.Water)
                {
                    names.Add((count < Prefixes.Length ? Prefixes[count] : "") + (count < Prefixes.Length ? "hydrate" : "Hydrate"));
                    continue;
                }

                var name = Get(translator, part);
                names.Add(name.EndsWith(IonSuffix) ? name[..^IonSuffix.Length] : name);
            }

            return string.Join(" ", names);
        }
    }
}
