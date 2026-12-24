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

        private static HeatReaction FindCombustion(Molecule metal)
        {
            if (metal == Molecules.Magnesium)
                return Burn(metal, Molecules.MagnesiumOxide, 1, 745, new Combustion(0.25, 5, new Color(0.95f, 0.97f, 1)));
            if (metal == Molecules.Sodium)
                return Burn(metal, Molecules.SodiumPeroxide, 2, 400, new Combustion(0.3, 1.6f, new Color(1, 0.72f, 0.1f)));
            if (metal == Molecules.Zinc)
                return Burn(metal, Molecules.ZincOxide, 1, 1000, new Combustion(0.3, 1.5f, new Color(0.55f, 1, 0.85f)));
            if (metal == Molecules.Iron)
                return Burn(metal, Molecules.Magnetite, 3, 1000, new Combustion(0.4, 0.9f, new Color(1, 0.62f, 0.25f), true));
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
