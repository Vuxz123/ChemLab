using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.api;
using com.ethnicthv.chemlab.engine.api.element;
using com.ethnicthv.chemlab.engine.api.molecule.group;
using com.ethnicthv.chemlab.engine.api.reaction;
using com.ethnicthv.chemlab.engine.formula;
using com.ethnicthv.chemlab.engine.molecule;
using com.ethnicthv.chemlab.engine.molecule.group.functional;

namespace com.ethnicthv.chemlab.engine.reaction.generic
{
    /// <summary>
    /// Water and strong bases take the halogen of a carbon chain and leave an alcohol. It takes months, unless the carbon has
    /// three others next to it. A halogen on a benzene ring or a double bond stays.
    /// </summary>
    /// <remarks>
    /// The rates in water are the ones at 25 degrees in table 5.2 of Mabey and Mill, J. Phys. Chem. Ref. Data 7, 383 (1978), and
    /// the ones in a base are in table 4.2 and 5.1. A base also makes alkenes, which is not done here.
    /// </remarks>
    public sealed class HalideReactions : OrganicReaction
    {
        // For methyl, primary, secondary and tertiary halides. Of the last ones only the chloride is measured
        private static readonly Dictionary<Element, double[]> InWater = new()
        {
            { Element.Chlorine, new[] { 2.37E-8, 2.1E-7, 2.12E-7, 3.02E-2 } },
            { Element.Bromine, new[] { 4.09E-7, 2.64E-7, 3.86E-6, 1.2 } },
            { Element.Iodine, new[] { 7.28E-8, 1.62E-7, 2.77E-6, 3 } }
        };

        // Measured for the methyl halides
        private static readonly Dictionary<Element, (double Rate, double Energy)> InBase = new()
        {
            { Element.Chlorine, (6.18E-6, 101.7) }, { Element.Bromine, (1.41E-4, 96.3) }, { Element.Iodine, (6.47E-5, 92.9) }
        };

        // Estimated: a longer chain is in the way of the hydroxide
        private const double PrimaryPart = 0.1;

        // Measured for benzyl chloride, compared to ethyl chloride
        private const double BenzylFactor = 61;

        private const double Energy = 107;
        private const double TertiaryEnergy = 97;

        // In kJ for a mole, from the energies of tert-butyl chloride and ethyl bromide
        private const double Heat = -26;
        private const double NeutralizationHeat = -55.8;

        protected override IEnumerable<(Molecule Molecule, Molecule Reagent)> FindPairs(ReactionContext context)
        {
            foreach (var halide in GetMembers(context, MoleculeGroup.Halide))
            {
                if (context.ContainsMolecule(Molecules.Water)) yield return (halide, Molecules.Water);
                if (context.ContainsMolecule(Molecules.Hydroxide)) yield return (halide, Molecules.Hydroxide);
            }
        }

        protected override IEnumerable<ReactingReaction> Create(Molecule molecule, Molecule reagent)
        {
            var (oxygen, hydrogen) = (Molecules.Water.GetAtoms().First(atom => atom.GetElement() == Element.Oxygen),
                Molecules.Water.GetAtoms().First(atom => atom.GetElement() == Element.Hydrogen));
            foreach (var halide in molecule.GetAtomsInGroup(MoleculeGroup.Halide).Cast<HalideFunctionalGroup>())
            {
                var element = halide.Halogen.GetElement();
                if (!InWater.TryGetValue(element, out var rates) || !CanLeave(molecule, halide)) continue;
                //Note: three halogens on a carbon hold each other, so chloroform and iodoform stay
                if (GetNeighbors(molecule, halide.Carbon).Count(atom => InWater.ContainsKey(atom.GetElement())) > 2) continue;

                var products = Rearrange(molecule, Molecules.Water, new[] { (halide.Carbon, halide.Halogen), (oxygen, hydrogen) },
                    new[] { (halide.Carbon, oxygen, Bond.BondType.Single) }.Append((halide.Halogen, hydrogen, Bond.BondType.Single)));
                var alcohol = products?.Find(product => product.GetMolecularFormula().ContainsKey(Element.Carbon));
                if (alcohol == null) continue;

                var ion = Molecule.Builder.Create(true)
                    .Structure(Formula.Deserialize("linear:" + ElementProperty.GetElementProperty(element).Symbol + "^-1")).Build();
                if (reagent == Molecules.Water)
                {
                    var isBenzyl = halide.Degree == 1 && GetNeighbors(molecule, halide.Carbon).Any(atom => IsInAromaticRing(molecule, atom));
                    //Note: the acid is a strong one, so it is always ions
                    yield return Build("halide_hydrolysis", new[] { molecule, Molecules.Water }, new[] { alcohol, Molecules.Proton, ion },
                        null, rates[halide.Degree] * (isBenzyl ? BenzylFactor : 1) / PureWater,
                        halide.Degree == 3 ? TertiaryEnergy : Energy, Heat);
                }
                else if (halide.Degree < 2)
                {
                    var (rate, energy) = InBase[element];
                    yield return Build("halide_with_base", new[] { molecule, Molecules.Hydroxide }, new[] { alcohol, ion }, null,
                        rate * (halide.Degree == 0 ? 1 : PrimaryPart), energy, Heat + NeutralizationHeat);
                }
            }
        }

        /// <summary>
        /// Only from a carbon with four neighbors. Two halogens on one carbon hold each other, as in chloroform.
        /// </summary>
        private static bool CanLeave(Molecule molecule, HalideFunctionalGroup halide)
        {
            var neighbors = GetNeighbors(molecule, halide.Carbon).ToList();
            return neighbors.Count == 4 && neighbors.Count(atom =>
                atom.GetElement() is Element.Fluorine or Element.Chlorine or Element.Bromine or Element.Iodine) == 1;
        }

        private static bool IsInAromaticRing(Molecule molecule, api.atom.Atom atom)
        {
            return molecule.GetAtomsInGroup(MoleculeGroup.Aromatic).Any(ring => ((AromaticFunctionalGroup)ring).Atoms.Contains(atom));
        }
    }
}
