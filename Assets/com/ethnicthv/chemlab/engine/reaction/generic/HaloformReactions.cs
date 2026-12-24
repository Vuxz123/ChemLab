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
    /// In a base, iodine cuts the methyl group next to a carbonyl off and makes yellow iodoform of it. Alcohols that become such a
    /// carbonyl do it too, as ethanol. Bleach makes chloroform in the same way.
    /// </summary>
    public sealed class HaloformReactions : OrganicReaction
    {
        // The slow step is that the base takes a proton, so the halogen makes no difference. Published for acetone, in moles for a
        // liter and a second: https://cdnsciencepub.com/doi/pdf/10.1139/v86-208. The others are taken as the same, and the energy
        // is estimated
        private const double Rate = 0.173;
        private const double Energy = 50;

        // The heats and the rates of the alcohols are estimated: ethanol has to be warmed
        private const double AlcoholEnergy = 65;
        private const double AlcoholHeat = -200;
        private static readonly (Molecule Oxidant, Molecule Ion, Molecule Haloform, double AlcoholRate, double Heat)[] Oxidants =
        {
            (Molecules.Hypoiodite, Molecules.Iodide, Molecules.Iodoform, 5E-3, -180),
            (Molecules.Hypochlorite, Molecules.Chloride, Molecules.Chloroform, 1E-4, -500)
        };

        protected override IEnumerable<(Molecule Molecule, Molecule Reagent)> FindPairs(ReactionContext context)
        {
            var oxidants = Oxidants.Select(entry => entry.Oxidant).Where(context.ContainsMolecule).ToList();
            if (oxidants.Count == 0 || !context.ContainsMolecule(Molecules.Hydroxide)) return Enumerable.Empty<(Molecule, Molecule)>();
            var molecules = GetMembers(context, MoleculeGroup.Ketone).Concat(GetMembers(context, MoleculeGroup.Aldehyde))
                .Concat(GetMembers(context, MoleculeGroup.Alcohol)).Distinct().ToList();
            return from molecule in molecules from oxidant in oxidants select (molecule, oxidant);
        }

        protected override IEnumerable<ReactingReaction> Create(Molecule molecule, Molecule reagent)
        {
            var (oxidant, ion, haloform, alcoholRate, heat) = Oxidants.First(entry => entry.Oxidant == reagent);
            foreach (var carbonyl in new[] { MoleculeGroup.Ketone, MoleculeGroup.Aldehyde }.SelectMany(molecule.GetAtomsInGroup)
                         .Cast<CarbonylFunctionalGroup>())
            {
                var methyl = FindMethyl(molecule, carbonyl.Carbon);
                if (methyl != null && Cut(molecule, carbonyl.Carbon, methyl) is { } rest)
                    yield return Start("haloform", Rate, Energy, heat).AddReactant(molecule).AddReactant(oxidant, 3, 0)
                        .AddCatalyst(Molecules.Hydroxide, 1).AddProduct(haloform).AddProduct(rest).AddProduct(Molecules.Hydroxide, 2).Build();
            }

            foreach (var alcohol in molecule.GetAtomsInGroup(MoleculeGroup.Alcohol).Cast<AlcoholFunctionalGroup>())
            {
                var hydrogen = GetNeighbors(molecule, alcohol.Carbon).FirstOrDefault(atom => atom.GetElement() == Element.Hydrogen);
                var methyl = FindMethyl(molecule, alcohol.Carbon);
                if (hydrogen == null || methyl == null) continue;
                //Note: the carbonyl reacts before it can leave the water, so this is done in one step
                var carbonyl = OrganicOxidation.MakeCarbonyl(molecule, alcohol, hydrogen);
                var carbon = carbonyl.GetAtomsInGroup(MoleculeGroup.Ketone).Concat(carbonyl.GetAtomsInGroup(MoleculeGroup.Aldehyde))
                    .Cast<CarbonylFunctionalGroup>().Select(group => group.Carbon).FirstOrDefault(atom => FindMethyl(carbonyl, atom) != null);
                if (carbon == null || Cut(carbonyl, carbon, FindMethyl(carbonyl, carbon)) is not { } rest) continue;
                yield return Start("haloform_oxidation", alcoholRate, AlcoholEnergy, AlcoholHeat + heat).AddReactant(molecule)
                    .AddReactant(oxidant, 4, 1).AddProduct(haloform).AddProduct(rest).AddProduct(ion).AddProduct(Molecules.Hydroxide, 2)
                    .AddProduct(Molecules.Water).Build();
            }
        }

        private static Atom FindMethyl(Molecule molecule, Atom carbon)
        {
            return GetNeighbors(molecule, carbon).FirstOrDefault(atom => atom.GetElement() == Element.Carbon &&
                GetNeighbors(molecule, atom).Count(other => other.GetElement() == Element.Hydrogen) == 3);
        }

        /// <returns> The ion of the acid that is left without the methyl group, null if there is none </returns>
        private static Molecule Cut(Molecule molecule, Atom carbon, Atom methyl)
        {
            var oxygen = Molecules.Water.GetAtoms().First(atom => atom.GetElement() == Element.Oxygen);
            var hydrogen = Molecules.Water.GetAtoms().First(atom => atom.GetElement() == Element.Hydrogen);
            var acid = Rearrange(molecule, Molecules.Water, new[] { (carbon, methyl), (oxygen, hydrogen) },
                    new[] { (carbon, oxygen, Bond.BondType.Single), (methyl, hydrogen, Bond.BondType.Single) })
                ?.Find(part => part.GetAtomsInGroup(MoleculeGroup.CarboxylicAcid).Any());
            return acid == null ? null : OrganicAcids.FindBase(acid);
        }
    }
}
