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
    /// three others next to it. A strong base also takes a hydrogen of the next carbon and leaves an alkene, more so with more
    /// carbons around and when it is hot. A halogen on a benzene ring or a double bond stays.
    /// </summary>
    /// <remarks>
    /// The rates in water are the ones at 25 degrees in table 5.2 of Mabey and Mill, J. Phys. Chem. Ref. Data 7, 383 (1978), and
    /// the ones in a base are in table 4.2 and 5.1.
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

        // A tertiary halide falls apart alone, and it is the water around the ions that lets it. Tert-butyl chloride was measured in
        // mixtures with ethanol, and each half of the water makes it this much slower. The numbers are the ones of
        // https://en.wikipedia.org/wiki/Grunwald-Winstein_equation, and this agrees with them within a factor of about two
        private const int TertiaryWaterOrder = 5;

        // A part of it becomes an alkene. The part in water is estimated. With one order less there is more of it in alcohol, about
        // a fifth at 80 percent. Published for tert-butyl bromide in pure ethanol: 19 percent, see the next source
        private const double TertiaryAlkenePart = 0.05;

        // Isopropyl bromide, measured by Dhar, Hughes and Ingold with ethoxide in ethanol, as quoted in https://arxiv.org/pdf/1101.5060.
        // Hydroxide in water is taken as the same, as nothing was found for it
        private const double SecondaryRate = 2.88E-6;
        private const double AlkenePart = 0.803;

        // For primary, secondary and tertiary bromides, compared to a secondary one. Read from a chart for 55 degrees:
        // https://chem.libretexts.org/Bookshelves/Organic_Chemistry/Organic_Chemistry_-Part_1_Fundamentals_(Malik)/06:_Alkyl_halides_and_Nucleophilic_substitutions_and_elmiminations/6.03:_E2_reactions
        private static readonly double[] EliminationParts = { 0, 1 / 6.0, 1, 7 };

        // Estimated, compared to a bromide
        private static readonly Dictionary<Element, double> EliminationFactors = new()
        {
            { Element.Chlorine, 0.02 }, { Element.Bromine, 1 }, { Element.Iodine, 3 }
        };

        // Estimated: more than the other way, so there is more alkene when it is hot
        private const double EliminationEnergy = 108;

        // The alcohol takes this when it loses water
        private const double WaterLossHeat = 50;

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
                    if (halide.Degree == 3)
                    {
                        var olefin = FindAlkene();
                        var part = olefin == null ? 0 : TertiaryAlkenePart;
                        yield return CreateTertiary("tertiary_halide_hydrolysis", molecule, 1, TertiaryWaterOrder,
                            rates[3] * (1 - part), Heat, alcohol, ion);
                        if (olefin != null)
                            yield return CreateTertiary("tertiary_halide_elimination", molecule, 0, TertiaryWaterOrder - 1,
                                rates[3] * part, Heat + WaterLossHeat, olefin, ion);
                        continue;
                    }

                    yield return Build("halide_hydrolysis", new[] { molecule, Molecules.Water }, new[] { alcohol, Molecules.Proton, ion },
                        null, rates[halide.Degree] * (isBenzyl ? BenzylFactor : 1) / PureWater, Energy, Heat);
                }
                else
                {
                    var (rate, energy) = InBase[element];
                    if (halide.Degree < 3)
                        yield return Build("halide_with_base", new[] { molecule, Molecules.Hydroxide }, new[] { alcohol, ion }, null,
                            halide.Degree == 2 ? SecondaryRate * (1 - AlkenePart) * rate / InBase[Element.Bromine].Rate
                                : rate * (halide.Degree == 0 ? 1 : PrimaryPart), energy, Heat + NeutralizationHeat);

                    var alkene = FindAlkene();
                    if (alkene != null)
                        yield return Build("halide_elimination", new[] { molecule, Molecules.Hydroxide }, new[] { alkene, ion, Molecules.Water }, null,
                            SecondaryRate * AlkenePart * EliminationParts[halide.Degree] * EliminationFactors[element], EliminationEnergy,
                            Heat + NeutralizationHeat + WaterLossHeat);
                }

                Molecule FindAlkene()
                {
                    return AlkeneReactions.Eliminate(molecule, halide.Carbon, halide.Halogen)
                        ?.Find(product => product.GetMolecularFormula().ContainsKey(Element.Carbon));
                }
            }
        }

        private static ReactingReaction CreateTertiary(string id, Molecule halide, int water, int waterOrder, double rate, double heat,
            Molecule product, Molecule ion)
        {
            var builder = Start(id, rate / System.Math.Pow(PureWater, waterOrder), TertiaryEnergy, heat).AddReactant(halide);
            if (water > 0) builder.AddReactant(Molecules.Water, water, waterOrder);
            else builder.AddCatalyst(Molecules.Water, waterOrder);
            return builder.AddProduct(product).AddProduct(Molecules.Proton).AddProduct(ion).Build();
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
