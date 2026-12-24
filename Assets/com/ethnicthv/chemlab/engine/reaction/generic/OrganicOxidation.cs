using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.api;
using com.ethnicthv.chemlab.engine.api.atom;
using com.ethnicthv.chemlab.engine.api.element;
using com.ethnicthv.chemlab.engine.api.molecule.group;
using com.ethnicthv.chemlab.engine.api.reaction;
using com.ethnicthv.chemlab.engine.formula;
using com.ethnicthv.chemlab.engine.molecule;
using com.ethnicthv.chemlab.engine.molecule.group.functional;

namespace com.ethnicthv.chemlab.engine.reaction.generic
{
    /// <summary>
    /// Primary alcohols become aldehydes and then acids, secondary ones become ketones, and tertiary ones stay. Dichromate and
    /// permanganate do it in an acid, bromine water only with aldehydes. Silver with ammonia makes a mirror with an aldehyde,
    /// and blue copper hydroxide becomes the red oxide when it is hot, also as the clear solution of Fehling.
    /// </summary>
    public sealed class OrganicOxidation : OrganicReaction
    {
        // For a mole of everything in a liter and a second. All of them are estimated. A student's report has 0.05
        // for ethanol and dichromate, which does not say how much acid there was, and about 3 moles in a liter are supposed here
        private static readonly (Molecule Oxidant, double Alcohol, double Aldehyde)[] Oxidants =
        {
            (Molecules.Dichromate, 0.017, 0.03), (Molecules.Permanganate, 0.05, 1), (Molecules.Bromine, 0, 0.005)
        };

        private const double SecondaryFactor = 2;
        private const double Energy = 50;

        // Estimated: the mirror takes some minutes, less when it is warm
        private const double MirrorRate = 3;
        private const double MirrorEnergy = 60;
        private const double MirrorHeat = -250;

        // Estimated: nothing happens in the cold, and it takes about a minute near the boiling point, with tartrate or without
        private const double CopperRate = 2.4E-4;
        private const double CopperEnergy = 100;
        private const double CopperHeat = -170;

        // In kJ for two moles of electrons. Estimated for ethanol, acetaldehyde and acetic acid
        private const double AlcoholHeat = 76;
        private const double AldehydeHeat = 12;

        protected override IEnumerable<(Molecule Molecule, Molecule Reagent)> FindPairs(ReactionContext context)
        {
            var molecules = GetMembers(context, MoleculeGroup.Alcohol).Concat(GetMembers(context, MoleculeGroup.Aldehyde)).Distinct().ToList();
            if (molecules.Count == 0) yield break;
            foreach (var reagent in Oxidants.Select(entry => entry.Oxidant).Append(Molecules.DiamminesilverIon).Where(context.ContainsMolecule))
            {
                foreach (var molecule in molecules) yield return (molecule, reagent);
            }

            if (!context.ContainsMolecule(Molecules.Hydroxide)) yield break;
            foreach (var copper in new[] { Molecules.CopperHydroxide, Molecules.CopperTartrateIon }.Where(context.ContainsMolecule))
            {
                foreach (var aldehyde in GetMembers(context, MoleculeGroup.Aldehyde)) yield return (aldehyde, copper);
            }
        }

        protected override IEnumerable<ReactingReaction> Create(Molecule molecule, Molecule reagent)
        {
            var aldehydes = molecule.GetAtomsInGroup(MoleculeGroup.Aldehyde).Cast<CarbonylFunctionalGroup>()
                .Select(aldehyde => MakeAcid(molecule, aldehyde)).ToList();
            if (reagent == Molecules.DiamminesilverIon || reagent == Molecules.CopperHydroxide || reagent == Molecules.CopperTartrateIon)
            {
                foreach (var acid in aldehydes)
                {
                    var ion = OrganicAcids.FindBase(acid);
                    if (ion != null) yield return reagent == Molecules.DiamminesilverIon ? CreateMirror(molecule, ion) : CreateRedOxide(molecule, reagent, ion);
                }

                yield break;
            }

            var (_, alcoholRate, aldehydeRate) = Oxidants.First(entry => entry.Oxidant == reagent);
            foreach (var acid in aldehydes) yield return Create(molecule, acid, reagent, true, aldehydeRate, AldehydeHeat);
            if (alcoholRate <= 0) yield break;

            foreach (var alcohol in molecule.GetAtomsInGroup(MoleculeGroup.Alcohol).Cast<AlcoholFunctionalGroup>())
            {
                var hydrogen = GetNeighbors(molecule, alcohol.Carbon).FirstOrDefault(atom => atom.GetElement() == Element.Hydrogen);
                //Note: not from a carbon with a double bond
                if (hydrogen == null || GetNeighbors(molecule, alcohol.Carbon).Count() != 4) continue;
                yield return Create(molecule, MakeCarbonyl(molecule, alcohol, hydrogen), reagent, false,
                    alcoholRate * (alcohol.Degree == 2 ? SecondaryFactor : 1), AlcoholHeat);
            }
        }

        /// <param name="takesWater"> Whether the oxygen of a molecule of water goes into the product </param>
        /// <param name="rate"> How many moles of the oxidant a second takes </param>
        private static ReactingReaction Create(Molecule molecule, Molecule product, Molecule oxidant, bool takesWater, double rate,
            double heat)
        {
            var taker = RedoxCouple.All.First(couple => couple.Oxidized == oxidant && couple.Electrons > 0);
            //Note: each molecule gives two electrons and two protons
            var (times, count) = taker.Electrons % 2 == 0 ? (1, taker.Electrons / 2) : (2, taker.Electrons);
            var balance = new Dictionary<Molecule, int>();
            foreach (var (entry, moles) in taker.OxidizedSide) Add(entry, -times * moles);
            foreach (var (entry, moles) in taker.ReducedSide) Add(entry, times * moles);
            Add(molecule, -count);
            Add(product, count);
            Add(Molecules.Proton, 2 * count);
            if (takesWater) Add(Molecules.Water, -count);

            var enthalpy = times * ReactionEnergy.Find(taker.OxidizedSide, taker.ReducedSide).Value.Enthalpy + count * heat;
            var builder = Start("organic_oxidation", rate / times, Energy, enthalpy);
            foreach (var (entry, moles) in balance)
            {
                if (moles < 0) builder.AddReactant(entry, -moles, entry == Molecules.Water ? 0 : 1);
                if (moles > 0) builder.AddProduct(entry, moles);
            }

            return builder.Build();

            void Add(Molecule entry, int moles) => balance[entry] = balance.GetValueOrDefault(entry) + moles;
        }

        private static ReactingReaction CreateMirror(Molecule aldehyde, Molecule ion)
        {
            return Start("silver_mirror", MirrorRate, MirrorEnergy, MirrorHeat).AddReactant(aldehyde)
                .AddReactant(Molecules.DiamminesilverIon, 2, 1).AddReactant(Molecules.Hydroxide, 3, 1).AddProduct(ion)
                .AddProduct(Molecules.Silver, 2).AddProduct(Molecules.Ammonia, 4).AddProduct(Molecules.Water, 2).Build();
        }

        /// <param name="copper"> The solid hydroxide, or the ion that tartrate makes of it </param>
        private static ReactingReaction CreateRedOxide(Molecule aldehyde, Molecule copper, Molecule ion)
        {
            var reaction = Start("copper_reduction", CopperRate, CopperEnergy, CopperHeat).AddReactant(aldehyde)
                .AddReactant(copper, 2, 1).AddReactant(Molecules.Hydroxide).AddProduct(ion)
                .AddProduct(Molecules.Copper1Oxide).AddProduct(Molecules.Water, 3);
            if (copper == Molecules.CopperTartrateIon) reaction.AddProduct(Molecules.Tartrate, 2);
            return reaction.Build();
        }

        internal static Molecule MakeCarbonyl(Molecule molecule, AlcoholFunctionalGroup alcohol, Atom hydrogen)
        {
            return Change(new[] { molecule }, new[]
            {
                (alcohol.Oxygen, alcohol.Hydrogen), (alcohol.Carbon, hydrogen), (alcohol.Carbon, alcohol.Oxygen)
            }, (alcohol.Carbon, alcohol.Oxygen, Bond.BondType.Double), alcohol.Hydrogen, hydrogen);
        }

        private static Molecule MakeAcid(Molecule molecule, CarbonylFunctionalGroup aldehyde)
        {
            var hydrogen = GetNeighbors(molecule, aldehyde.Carbon).First(atom => atom.GetElement() == Element.Hydrogen);
            var oxygen = Molecules.Water.GetAtoms().First(atom => atom.GetElement() == Element.Oxygen);
            var proton = Molecules.Water.GetAtoms().First(atom => atom.GetElement() == Element.Hydrogen);
            return Change(new[] { molecule, Molecules.Water }, new[] { (aldehyde.Carbon, hydrogen), (oxygen, proton) },
                (aldehyde.Carbon, oxygen, Bond.BondType.Single), hydrogen, proton);
        }

        /// <param name="protons"> The hydrogens that leave </param>
        private static Molecule Change(IEnumerable<Molecule> molecules, (Atom, Atom)[] broken, (Atom, Atom, Bond.BondType) made,
            params Atom[] protons)
        {
            var parts = Formula.Rearrange(molecules.Select(molecule => (Formula)molecule.GetFormula()), broken, new[] { made },
                protons.ToDictionary(atom => atom, _ => new Atom(Element.Hydrogen, 1)));
            var formula = parts.First(part => part.GetAtoms().Any(atom => atom.GetElement() == Element.Carbon));
            return Molecule.Builder.Create(true).Structure(formula).Build();
        }
    }
}
