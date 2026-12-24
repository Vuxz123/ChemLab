using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.api.element;
using com.ethnicthv.chemlab.engine.molecule;
using com.ethnicthv.chemlab.engine.reaction;
using UnityEngine;

namespace com.ethnicthv.chemlab.engine.solid
{
    /// <summary>
    /// Finds what heat does to a solid. How a salt breaks up depends on its ions, and when it does comes from the published
    /// energies, so new salts need nothing here.
    /// </summary>
    public static class HeatReactions
    {
        // Of steam, in kJ. The energy of the water itself is the one of the liquid
        private const double SteamEnthalpy = -241.82;
        private const double SteamGibbs = -228.57;

        // For salts without published energies: what a mole of the gas usually takes, and its entropy
        private const double UsualEnthalpy = 80;
        private const double UsualEntropy = 0.15;

        // In kelvins. Even when they could break up in the cold, crystals hold together until about here
        private const double Hydrate = 350;
        private const double Hydroxide = 400;
        private const double Hydrogencarbonate = 370;
        private const double Carbonate = 480;
        private const double Nitrate = 470;
        private const double Oxide = 430;

        // The oxide that is left of these takes the nitrogen dioxide back, so they only lose oxygen
        private static readonly HashSet<Element> AlkaliMetals = new()
        {
            Element.Sodium, Element.Potassium, Element.Rubidium, Element.Cesium
        };

        private static readonly Dictionary<Molecule, HeatReaction> Reactions = new();
        private static readonly Dictionary<(Molecule, Molecule), HeatReaction> Displacements = new();

        // Metals that take the oxygen of others, with the lowest temperature in kelvins and their oxide. The temperatures are
        // estimated: the powder of aluminum needs a burning strip of magnesium or a strong flame
        private static readonly (Molecule Metal, Molecule Ion, double Temperature)[] Takers =
        {
            (Molecules.Aluminum, Molecules.AluminumIon, 1150), (Molecules.Magnesium, Molecules.MagnesiumIon, 800),
            (Molecules.Zinc, Molecules.ZincIon, 900)
        };

        internal static readonly Molecule Slag = SaltCatalog.Get(Molecules.AluminumIon, Molecules.Oxide);

        private static readonly Combustion Thermite = new(0, 3, new Color(1, 0.85f, 0.6f), true);

        private static readonly (Molecule Metal, Molecule Ion)[] SulfideIons =
        {
            (Molecules.Iron, Molecules.Iron2Ion), (Molecules.Zinc, Molecules.ZincIon), (Molecules.Copper, Molecules.Copper2Ion),
            (Molecules.Silver, Molecules.SilverIon)
        };

        private static readonly Combustion Glow = new(0, 0.6f, new Color(1, 0.35f, 0.1f));

        // In kelvins. Estimated
        private const double Sulfide = 480;
        private const double AmmoniumSalt = 330;
        private const double Permanganate = 470;

        /// <returns> null if it only gets hot </returns>
        public static HeatReaction Find(Molecule solid)
        {
            lock (Reactions)
            {
                if (!Reactions.TryGetValue(solid, out var reaction))
                    Reactions[solid] = reaction = solid.IsSalt ? FindDecomposition(solid) : FindCombustion(solid);
                return reaction;
            }
        }

        /// <summary>
        /// A metal that becomes an oxide with the oxygen of another one, as aluminum with rust. The energy of both oxides decides.
        /// </summary>
        /// <param name="oxide"> Or sulfur, which becomes a sulfide with the metal </param>
        /// <returns> null if nothing happens </returns>
        public static HeatReaction Find(Molecule metal, Molecule oxide)
        {
            if (!metal.IsMetal || !oxide.IsSalt && oxide != Molecules.Sulfur) return null;
            lock (Reactions)
            {
                if (!Displacements.TryGetValue((metal, oxide), out var reaction))
                    Displacements[(metal, oxide)] = reaction = oxide == Molecules.Sulfur ? FindSulfide(metal) : FindDisplacement(metal, oxide);
                return reaction;
            }
        }

        private static HeatReaction FindDisplacement(Molecule metal, Molecule oxide)
        {
            var (_, ion, temperature) = Takers.FirstOrDefault(entry => entry.Metal == metal);
            var oxygen = oxide.Ions.FirstOrDefault(entry => entry.Ion == Molecules.Oxide).Count;
            var others = oxide.Ions.Where(entry => entry.Ion != Molecules.Oxide).ToList();
            if (ion == null || oxygen == 0 || others.Any(entry => entry.Ion.GetAtoms().Count != 1)) return null;

            var made = SaltCatalog.Get(ion, Molecules.Oxide);
            var (first, second) = (FormationEnergies.Find(oxide.GetFormula().Serialize()), FormationEnergies.Find(made.GetFormula().Serialize()));
            if (first.Enthalpy == null || first.Gibbs == null || second.Enthalpy == null || second.Gibbs == null) return null;

            //Note: for a mole of the metal
            var charges = ion.GetCharge();
            var used = charges / 2.0 / oxygen;
            var part = charges / 2.0 / made.Ions.First(entry => entry.Ion == Molecules.Oxide).Count;
            var gibbs = part * second.Gibbs.Value - used * first.Gibbs.Value;
            if (gibbs >= 0) return null;

            var products = others.GroupBy(entry => entry.Ion.GetAtoms()[0].GetElement())
                .Select(same => (GetMetal(same.Key), used * same.Sum(entry => entry.Count))).Append((made, part)).ToArray();
            if (products.Any(product => product.Item1 == metal)) return null;
            return new HeatReaction(metal, products, part * second.Enthalpy.Value - used * first.Enthalpy.Value, gibbs, temperature,
                Thermite, oxide, used);
        }

        private static HeatReaction FindSulfide(Molecule metal)
        {
            var ion = SulfideIons.FirstOrDefault(entry => entry.Metal == metal).Ion;
            if (ion == null) return null;
            var sulfide = SaltCatalog.Get(ion, Molecules.Sulfide);
            var energy = FormationEnergies.Find(sulfide.GetFormula().Serialize());
            var count = sulfide.Ions.First(entry => entry.Ion == ion).Count;
            //Note: all of these have a known energy
            return new HeatReaction(metal, new[] { (sulfide, 1.0 / count) }, energy.Enthalpy.Value / count, energy.Gibbs.Value / count,
                Sulfide, Glow, Molecules.Sulfur, 1.0 / count);
        }

        private static Molecule GetMetal(Element element)
        {
            return Molecule.Builder.Create(true)
                .Structure(formula.Formula.Deserialize("linear:" + api.ElementProperty.GetElementProperty(element).Symbol)).Build();
        }

        private static HeatReaction FindCombustion(Molecule metal)
        {
            if (metal == Molecules.Sulfur)
                return Burn(metal, Molecules.SulfurDioxide, 1, 505, new Combustion(0.1, 0.4f, new Color(0.25f, 0.35f, 1)));
            if (metal == Molecules.Magnesium)
                return Burn(metal, Molecules.MagnesiumOxide, 1, 745, new Combustion(0.25, 5, new Color(0.95f, 0.97f, 1)));
            if (metal == Molecules.Sodium)
                return Burn(metal, Molecules.SodiumPeroxide, 2, 400, new Combustion(0.3, 1.6f, new Color(1, 0.72f, 0.1f)));
            if (metal == Molecules.Zinc)
                return Burn(metal, Molecules.ZincOxide, 1, 1000, new Combustion(0.3, 1.5f, new Color(0.55f, 1, 0.85f)));
            if (metal == Molecules.Iron)
                return Burn(metal, Molecules.Magnetite, 3, 1000, new Combustion(0.4, 0.9f, new Color(1, 0.62f, 0.25f), true));
            if (metal == Molecules.Nickel)
                return Burn(metal, SaltCatalog.Get(Molecules.NickelIon, Molecules.Oxide), 1, 900, new Combustion(0, 0, Color.black));
            if (metal == Molecules.Copper)
                return Burn(metal, Molecules.CopperOxide, 1, 600, new Combustion(0, 0, Color.black));
            return null;
        }

        /// <param name="count"> How many atoms of the metal are in the oxide </param>
        private static HeatReaction Burn(Molecule metal, Molecule oxide, int count, double temperature, Combustion combustion)
        {
            //Note: all of these have a known energy
            var energy = oxide.GetFormationEnergy().Value;
            return new HeatReaction(metal, new[] { (oxide, 1.0 / count) }, energy.Enthalpy / count, energy.Gibbs / count,
                temperature, combustion);
        }

        private static HeatReaction FindDecomposition(Molecule salt)
        {
            var ions = salt.Ions;
            var water = Count(Molecules.Water);
            if (water > 0)
            {
                var dry = Molecule.CreateSalt(ions.Where(entry => entry.Ion != Molecules.Water).ToArray());
                return Create(salt, Hydrate, (dry, 1), (Molecules.Water, water));
            }

            //Note: what is left of a salt with two metals is not known
            if (ions.Count != 2) return null;
            var (metal, count) = ions.First(entry => entry.Ion.GetCharge() > 0);
            if (metal == Molecules.Ammonium) return FindAmmonium(salt, count);
            if (metal.GetAtoms().Count > 1) return null;
            var isAlkali = AlkaliMetals.Contains(metal.GetAtoms()[0].GetElement());

            if (Count(Molecules.Hydroxide) is var hydroxides and > 0)
                return Create(salt, Hydroxide, GetOxide(hydroxides / 2.0), (Molecules.Water, hydroxides / 2.0));
            if (Count(Molecules.Carbonate) is var carbonates and > 0)
                return Create(salt, Carbonate, GetOxide(carbonates), (Molecules.CarbonDioxide, carbonates));
            if (Count(Molecules.Hydrogencarbonate) is var acids and > 0)
                return Create(salt, Hydrogencarbonate, GetSalt(Molecules.Carbonate, acids / 2.0),
                    (Molecules.CarbonDioxide, acids / 2.0), (Molecules.Water, acids / 2.0));
            if (Count(Molecules.Nitrate) is var nitrates and > 0)
            {
                return isAlkali
                    ? Create(salt, Nitrate, GetSalt(Molecules.Nitrite, nitrates), (Molecules.Oxygen, nitrates / 2.0))
                    : Create(salt, Nitrate, GetOxide(nitrates / 2.0), (Molecules.NitrogenDioxide, nitrates),
                        (Molecules.Oxygen, nitrates / 4.0));
            }

            if (Count(Molecules.Permanganate) is var permanganates and > 0 && isAlkali)
                return Create(salt, Permanganate, GetSalt(Molecules.Manganate, permanganates / 2.0),
                    (Molecules.ManganeseDioxide, permanganates / 2.0), (Molecules.Oxygen, permanganates / 2.0));

            //Note: the oxides of noble metals do not last in the heat
            if (Count(Molecules.Oxide) is var oxides and > 0 && FindMetal(metal) is { } pure)
                return Create(salt, Oxide, (pure, count), (Molecules.Oxygen, oxides / 2.0));
            return null;

            int Count(Molecule ion) => ions.FirstOrDefault(entry => entry.Ion == ion).Count;
            (Molecule, double) GetOxide(double needed) => GetSalt(Molecules.Oxide, needed);

            (Molecule, double) GetSalt(Molecule ion, double needed)
            {
                var product = SaltCatalog.Get(metal, ion);
                return (product, needed / product.Ions.First(entry => entry.Ion == ion).Count);
            }
        }

        /// <summary>
        /// Ammonium gives its proton back when it is hot, and the acid leaves with the ammonia if it is a gas.
        /// </summary>
        private static HeatReaction FindAmmonium(Molecule salt, int count)
        {
            var (ion, ions) = salt.Ions.First(entry => entry.Ion.GetCharge() < 0);
            if (ion == Molecules.Chloride) return Create(salt, AmmoniumSalt, (Molecules.Ammonia, count), (Molecules.HydrochloricAcid, ions));
            if (ion == Molecules.Bromide) return Create(salt, AmmoniumSalt, (Molecules.Ammonia, count), (Molecules.HydrobromicAcid, ions));
            if (ion == Molecules.Hydrogencarbonate || ion == Molecules.Carbonate)
                return Create(salt, AmmoniumSalt, (Molecules.Ammonia, count), (Molecules.CarbonDioxide, ions), (Molecules.Water, ions));
            return null;
        }

        private static Molecule FindMetal(Molecule ion)
        {
            return ion == Molecules.SilverIon ? Molecules.Silver : ion == Molecules.Copper2Ion ? Molecules.Copper : null;
        }

        private static HeatReaction Create(Molecule salt, double lowestTemperature, params (Molecule Molecule, double Count)[] products)
        {
            //Note: the crystals decide here, and not what the solubility tells about the energy
            var published = FormationEnergies.Find(salt.GetFormula().Serialize());
            var gases = products.Where(product => !product.Molecule.IsSolid()).Sum(product => product.Count);
            var (enthalpy, gibbs) = (0.0, 0.0);
            if (salt.GetFormationEnergy() is not { } energy ||
                products.Any(product => product.Molecule.GetFormationEnergy() == null))
            {
                enthalpy = UsualEnthalpy * gases;
                gibbs = enthalpy - UsualEntropy * gases * ReactionEnergy.StandardTemperature;
                return new HeatReaction(salt, products, enthalpy, gibbs, lowestTemperature);
            }

            (enthalpy, gibbs) = (-energy.Enthalpy, -(published.Gibbs ?? energy.Gibbs));
            foreach (var (molecule, count) in products)
            {
                var product = molecule == Molecules.Water
                    ? new FormationEnergy(SteamEnthalpy, SteamGibbs)
                    : molecule.GetFormationEnergy().Value;
                enthalpy += count * product.Enthalpy;
                gibbs += count * product.Gibbs;
            }

            return new HeatReaction(salt, products, enthalpy, gibbs, lowestTemperature);
        }
    }
}
