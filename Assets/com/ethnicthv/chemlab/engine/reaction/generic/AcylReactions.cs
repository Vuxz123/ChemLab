using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.api;
using com.ethnicthv.chemlab.engine.api.atom;
using com.ethnicthv.chemlab.engine.api.element;
using com.ethnicthv.chemlab.engine.api.molecule.group;
using com.ethnicthv.chemlab.engine.api.reaction;
using com.ethnicthv.chemlab.engine.molecule;
using com.ethnicthv.chemlab.engine.molecule.group.functional;

namespace com.ethnicthv.chemlab.engine.reaction.generic
{
    /// <summary>
    /// Everything that changes places on a carbonyl group: acids and alcohols make esters, water and bases take esters and
    /// amides apart, and anhydrides and acyl halides give their group to water, alcohols and amines.
    /// </summary>
    /// <remarks>
    /// "Measured" are the values at 25 degrees in water of Mabey and Mill, "Critical review of hydrolysis of organic compounds
    /// in water under environmental conditions", J. Phys. Chem. Ref. Data 7, 383 (1978), tables 4.8 to 4.10, 4.18 and 5.6.
    /// </remarks>
    public sealed class AcylReactions : OrganicReaction
    {
        // Of a molecule. Without a limit, acids with several groups would make longer and longer chains
        private const int MaxAcylGroups = 4;

        // Measured, for esters of methanol, primary, secondary and tertiary alcohols: methyl, ethyl, isopropyl and tert-butyl acetate
        private static readonly double[] EsterInAcid = { 1.133E-4, 1.097E-4, 0.6E-4, 1.26E-4 };
        private static readonly double[] EsterInBase = { 0.179, 0.1077, 0.0262, 0.0015 };

        // Measured for phenyl acetate
        private const double PhenylEsterInAcid = 7.8E-5;
        private const double PhenylEsterInBase = 1.4;

        // Measured for ethyl benzoate in a base, compared to ethyl acetate. Taken as the same in an acid
        private const double AromaticAcylPart = 0.28;

        // The one in a base is measured for butyl acetate
        private const double EsterInAcidEnergy = 67.6;
        private const double EsterInBaseEnergy = 46.9;

        // Of an acid and an alcohol, with water. It is 4 for ethanol, the others are estimated: a crowded alcohol makes little ester
        private static readonly double[] EsterConstants = { 5, 4, 2, 0.005 };

        // Measured, for amides with none, one and two carbons on the nitrogen
        private static readonly double[] AmideInAcid = { 8.36E-6, 3.2E-7, 5.2E-7 };
        private static readonly double[] AmideInBase = { 4.71E-5, 5.46E-6, 1.1E-5 };
        private const double AmideInAcidEnergy = 82.8;
        private const double AmideInBaseEnergy = 57.8;

        // Published for acetic anhydride: 0.158 for a minute
        private const double AnhydrideWithWater = 2.6E-3 / PureWater;
        private const double AnhydrideEnergy = 50.2;

        // Measured for benzoyl chloride, but in water with acetone. The one of acetyl chloride is estimated, it reacts at once
        private const double AromaticHalideWithWater = 4.2E-2 / PureWater;
        private const double HalideWithWater = 100 / PureWater;
        private const double HalideEnergy = 60;

        // Estimated
        private const double AnhydrideInAcid = 1E-4;
        private const double AnhydrideInAcidEnergy = 60;
        private const double AnhydrideWithAmine = 10;
        private const double HalideWithAmine = 10000;
        private const double AromaticAminePart = 0.1;
        private const double AmineEnergy = 40;

        // In kJ for a mole, from the energies of ethyl acetate, acetic anhydride, acetyl chloride and acetamide
        private const double EsterWithWaterHeat = 3;
        private const double AmideWithWaterHeat = 28;
        private const double AnhydrideWithWaterHeat = -58;
        private const double HalideWithWaterHeat = -17;
        private const double NeutralizationHeat = -55.8;

        private static readonly MoleculeGroup[] Donors =
        {
            MoleculeGroup.Ester, MoleculeGroup.Amide, MoleculeGroup.AcidAnhydride, MoleculeGroup.AcylHalide,
            MoleculeGroup.CarboxylicAcid
        };

        private static readonly Molecule[] Acids = { Molecules.Proton, Molecules.SulfuricAcid };

        protected override IEnumerable<(Molecule Molecule, Molecule Reagent)> FindPairs(ReactionContext context)
        {
            var donors = Donors.SelectMany(group => GetMembers(context, group)).Distinct().ToList();
            if (donors.Count == 0) yield break;

            var reagents = new[] { Molecules.Water, Molecules.Hydroxide, Molecules.Ammonia }.Where(context.ContainsMolecule)
                .Concat(GetMembers(context, MoleculeGroup.Alcohol)).Concat(GetMembers(context, MoleculeGroup.Phenol))
                .Concat(GetMembers(context, MoleculeGroup.Amine)).Distinct().ToList();
            foreach (var donor in donors)
            {
                //Note: a molecule does not react with another one of the same kind
                foreach (var reagent in reagents.Where(reagent => reagent != donor)) yield return (donor, reagent);
            }
        }

        protected override IEnumerable<ReactingReaction> Create(Molecule molecule, Molecule reagent)
        {
            foreach (var group in Donors)
            {
                foreach (var donor in molecule.GetAtomsInGroup(group).Cast<AcylFunctionalGroup>())
                {
                    foreach (var reaction in Create(molecule, group, donor, reagent)) yield return reaction;
                }
            }
        }

        private static IEnumerable<ReactingReaction> Create(Molecule molecule, MoleculeGroup group, AcylFunctionalGroup donor,
            Molecule reagent)
        {
            if (reagent == Molecules.Hydroxide) return CreateInBase(molecule, group, donor);
            if (reagent == Molecules.Water) return CreateWithWater(molecule, group, donor);
            if (reagent == Molecules.Ammonia) return CreateWithAmine(molecule, group, donor, reagent, FindSite(reagent, Element.Nitrogen), 1);

            var alcohols = reagent.GetAtomsInGroup(MoleculeGroup.Alcohol).Cast<AlcoholFunctionalGroup>()
                .SelectMany(alcohol => CreateWithAlcohol(molecule, group, donor, reagent, alcohol, false));
            var phenols = reagent.GetAtomsInGroup(MoleculeGroup.Phenol).Cast<AlcoholFunctionalGroup>()
                .SelectMany(phenol => CreateWithAlcohol(molecule, group, donor, reagent, phenol, true));
            var amines = reagent.GetAtomsInGroup(MoleculeGroup.Amine).Cast<AmineFunctionalGroup>()
                .Where(amine => amine.HydrogenCount > 0).SelectMany(amine =>
                {
                    var hydrogen = GetNeighbors(reagent, amine.Nitrogen).First(atom => atom.GetElement() == Element.Hydrogen);
                    var isAromatic = GetNeighbors(reagent, amine.Nitrogen).Any(atom => IsInAromaticRing(reagent, atom));
                    return CreateWithAmine(molecule, group, donor, reagent, (amine.Nitrogen, hydrogen), isAromatic ? AromaticAminePart : 1);
                });
            return alcohols.Concat(phenols).Concat(amines);
        }

        private static IEnumerable<ReactingReaction> CreateWithWater(Molecule molecule, MoleculeGroup group, AcylFunctionalGroup donor)
        {
            if (group == MoleculeGroup.CarboxylicAcid) yield break;
            var products = Exchange(molecule, donor, Molecules.Water, FindSite(Molecules.Water, Element.Oxygen));
            if (products == null) yield break;
            var reactants = new[] { molecule, Molecules.Water };

            switch (group)
            {
                case MoleculeGroup.Ester:
                    foreach (var acid in Acids)
                        yield return Build("ester_hydrolysis", reactants, products, acid, GetEsterRate(molecule, donor) / PureWater,
                            EsterInAcidEnergy, EsterWithWaterHeat);
                    break;
                case MoleculeGroup.Amide:
                    foreach (var acid in Acids)
                        yield return Build("amide_hydrolysis", reactants, products, acid,
                            AmideInAcid[2 - ((AmideFunctionalGroup)donor).HydrogenCount] / PureWater, AmideInAcidEnergy, AmideWithWaterHeat);
                    break;
                case MoleculeGroup.AcidAnhydride:
                    yield return Build("anhydride_hydrolysis", reactants, products, null, AnhydrideWithWater, AnhydrideEnergy,
                        AnhydrideWithWaterHeat);
                    break;
                case MoleculeGroup.AcylHalide when CanLeave(donor):
                    yield return Build("acyl_halide_hydrolysis", reactants, products, null, GetHalideRate(molecule, donor), HalideEnergy,
                        HalideWithWaterHeat);
                    break;
            }
        }

        /// <summary>
        /// The base keeps the acid, so nothing goes back.
        /// </summary>
        private static IEnumerable<ReactingReaction> CreateInBase(Molecule molecule, MoleculeGroup group, AcylFunctionalGroup donor)
        {
            if (group is not (MoleculeGroup.Ester or MoleculeGroup.Amide)) yield break;
            var products = Exchange(molecule, donor, Molecules.Water, FindSite(Molecules.Water, Element.Oxygen));
            var acid = products?.FirstOrDefault(product => product.GetAtomsInGroup(MoleculeGroup.CarboxylicAcid).Count > 0);
            var ion = acid == null ? null : OrganicAcids.FindBase(acid);
            if (ion == null) yield break;

            products[products.IndexOf(acid)] = ion;
            var reactants = new[] { molecule, Molecules.Hydroxide };
            if (group == MoleculeGroup.Ester)
            {
                var alcohol = FindAlcoholCarbon(molecule, donor);
                var rate = IsInAromaticRing(molecule, alcohol) ? PhenylEsterInBase : EsterInBase[CountCarbons(molecule, alcohol)];
                yield return Build("saponification", reactants, products, null, rate * GetAcylPart(molecule, donor), EsterInBaseEnergy,
                    EsterWithWaterHeat + NeutralizationHeat);
            }
            else
            {
                yield return Build("amide_saponification", reactants, products, null,
                    AmideInBase[2 - ((AmideFunctionalGroup)donor).HydrogenCount], AmideInBaseEnergy, AmideWithWaterHeat + NeutralizationHeat);
            }
        }

        private static IEnumerable<ReactingReaction> CreateWithAlcohol(Molecule molecule, MoleculeGroup group, AcylFunctionalGroup donor,
            Molecule reagent, AlcoholFunctionalGroup alcohol, bool isPhenol)
        {
            //Note: phenols make nearly no ester with an acid, and esters and amides keep their own group
            if (group is MoleculeGroup.Ester or MoleculeGroup.Amide || group == MoleculeGroup.CarboxylicAcid && isPhenol) yield break;
            var products = Exchange(molecule, donor, reagent, (alcohol.Oxygen, alcohol.Hydrogen));
            if (products == null) yield break;
            var reactants = new[] { molecule, reagent };

            switch (group)
            {
                case MoleculeGroup.CarboxylicAcid:
                    //Note: as fast as the ester falls apart, times the constant of the equilibrium
                    var rate = EsterInAcid[alcohol.Degree] * GetAcylPart(molecule, donor) * EsterConstants[alcohol.Degree] / PureWater;
                    foreach (var acid in Acids)
                        yield return Build("esterification", reactants, products, acid, rate, EsterInAcidEnergy - EsterWithWaterHeat,
                            -EsterWithWaterHeat);
                    break;
                case MoleculeGroup.AcidAnhydride:
                    if (!isPhenol)
                        yield return Build("anhydride_with_alcohol", reactants, products, null, AnhydrideWithWater, AnhydrideEnergy,
                            AnhydrideWithWaterHeat - EsterWithWaterHeat);
                    foreach (var acid in Acids)
                        yield return Build("anhydride_with_alcohol_in_acid", reactants, products, acid, AnhydrideInAcid,
                            AnhydrideInAcidEnergy, AnhydrideWithWaterHeat - EsterWithWaterHeat);
                    break;
                case MoleculeGroup.AcylHalide when CanLeave(donor):
                    yield return Build("acyl_halide_with_alcohol", reactants, products, null, GetHalideRate(molecule, donor), HalideEnergy,
                        HalideWithWaterHeat - EsterWithWaterHeat);
                    break;
            }
        }

        private static IEnumerable<ReactingReaction> CreateWithAmine(Molecule molecule, MoleculeGroup group, AcylFunctionalGroup donor,
            Molecule reagent, (Atom, Atom) site, double part)
        {
            var isAnhydride = group == MoleculeGroup.AcidAnhydride;
            if (!isAnhydride && !(group == MoleculeGroup.AcylHalide && CanLeave(donor))) yield break;
            var products = Exchange(molecule, donor, reagent, site);
            if (products == null) yield break;

            yield return Build("amide_formation", new[] { molecule, reagent }, products, null,
                part * (isAnhydride ? AnhydrideWithAmine : HalideWithAmine), AmineEnergy,
                (isAnhydride ? AnhydrideWithWaterHeat : HalideWithWaterHeat) - AmideWithWaterHeat);
        }

        /// <summary>
        /// The reagent takes the place of the group that leaves, which gets the hydrogen.
        /// </summary>
        private static List<Molecule> Exchange(Molecule molecule, AcylFunctionalGroup donor, Molecule reagent, (Atom Atom, Atom Hydrogen) site)
        {
            var products = Rearrange(molecule, reagent, new[] { (donor.Carbon, donor.LeavingAtom), (site.Atom, site.Hydrogen) },
                new[] { (donor.Carbon, site.Atom, Bond.BondType.Single), (donor.LeavingAtom, site.Hydrogen, Bond.BondType.Single) });
            return products == null || products.Any(product => Donors.Sum(group => product.GetAtomsInGroup(group).Count) > MaxAcylGroups)
                ? null
                : products;
        }

        private static (Atom, Atom) FindSite(Molecule molecule, Element element)
        {
            var atom = molecule.GetAtoms().First(entry => entry.GetElement() == element);
            return (atom, GetNeighbors(molecule, atom).First(entry => entry.GetElement() == Element.Hydrogen));
        }

        private static double GetEsterRate(Molecule molecule, AcylFunctionalGroup ester)
        {
            var alcohol = FindAlcoholCarbon(molecule, ester);
            return GetAcylPart(molecule, ester) *
                   (IsInAromaticRing(molecule, alcohol) ? PhenylEsterInAcid : EsterInAcid[CountCarbons(molecule, alcohol)]);
        }

        private static double GetHalideRate(Molecule molecule, AcylFunctionalGroup halide)
        {
            return IsAromaticAcyl(molecule, halide) ? AromaticHalideWithWater : HalideWithWater;
        }

        //Note: only these acids are known here
        private static bool CanLeave(AcylFunctionalGroup halide)
        {
            return halide.LeavingAtom.GetElement() is Element.Chlorine or Element.Bromine;
        }

        private static double GetAcylPart(Molecule molecule, AcylFunctionalGroup donor)
        {
            return IsAromaticAcyl(molecule, donor) ? AromaticAcylPart : 1;
        }

        private static bool IsAromaticAcyl(Molecule molecule, AcylFunctionalGroup donor)
        {
            return GetNeighbors(molecule, donor.Carbon).Any(atom => IsInAromaticRing(molecule, atom));
        }

        private static Atom FindAlcoholCarbon(Molecule molecule, AcylFunctionalGroup ester)
        {
            return GetNeighbors(molecule, ester.LeavingAtom).First(atom => atom != ester.Carbon);
        }

        private static int CountCarbons(Molecule molecule, Atom atom)
        {
            return GetNeighbors(molecule, atom).Count(other => other.GetElement() == Element.Carbon);
        }

        private static bool IsInAromaticRing(Molecule molecule, Atom atom)
        {
            return molecule.GetAtomsInGroup(MoleculeGroup.Aromatic).Any(ring => ((AromaticFunctionalGroup)ring).Atoms.Contains(atom));
        }
    }
}
