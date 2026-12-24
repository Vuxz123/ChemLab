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
    /// An acid puts water on a double bond or takes it out of an alcohol, and dry hydrogen halides open the bond too. The
    /// hydrogen goes to the carbon that has more of them already, as the rule of Markovnikov says. Permanganate loses its color
    /// with a double bond and puts two hydroxides on it.
    /// </summary>
    public sealed class AlkeneReactions : OrganicReaction
    {
        // For a carbon that has none, one, two or three others next to it when it holds the charge. Only the order is known, from
        // https://research.cm.utexas.edu/nbauld/teach/alkenes3.html: isobutene is faster than propene, and that than ethylene.
        // The numbers and energies were not compared to a source
        private static readonly double[] WaterRates = { 1.6E-15, 1.6E-15, 2.4E-9, 3.7E-4 };
        private static readonly double[] WaterEnergies = { 140, 140, 100, 85 };

        // How much more alcohol than alkene there is at the end in water. Estimated from their energies
        private static readonly double[] WaterConstants = { 3E4, 3E4, 3E4, 1E4 };
        private const double WaterHeat = -50;

        // Estimated: sulfuric acid needs 170 degrees for ethanol, about 120 for isopropanol, and 80 for tert-butanol
        private static readonly double[] DryRates = { 3.5E-11, 3.5E-11, 8E-9, 1E-5 };
        private static readonly double[] DryEnergies = { 130, 130, 120, 100 };

        // Estimated
        private static readonly double[] BromideRates = { 1E-9, 1E-9, 1E-5, 1E-2 };
        private const double ChloridePart = 0.01;
        private const double HalideEnergy = 70;
        private const double HalideHeat = -80;

        // Estimated, the color is gone after some seconds
        private const double PermanganateRate = 5;
        private const double PermanganateEnergy = 35;
        private const double PermanganateHeat = -800;

        private static readonly Molecule[] Halides = { Molecules.HydrobromicAcid, Molecules.HydrochloricAcid };

        protected override IEnumerable<(Molecule Molecule, Molecule Reagent)> FindPairs(ReactionContext context)
        {
            foreach (var alkene in GetMembers(context, MoleculeGroup.Alkene))
            {
                if (context.ContainsMolecule(Molecules.Proton)) yield return (alkene, Molecules.Water);
                foreach (var halide in Halides.Where(context.ContainsMolecule)) yield return (alkene, halide);
                if (context.ContainsMolecule(Molecules.Permanganate)) yield return (alkene, Molecules.Permanganate);
            }

            foreach (var alcohol in GetMembers(context, MoleculeGroup.Alcohol))
            {
                if (context.ContainsMolecule(Molecules.Proton)) yield return (alcohol, Molecules.Proton);
                if (context.ContainsMolecule(Molecules.SulfuricAcid)) yield return (alcohol, Molecules.SulfuricAcid);
            }
        }

        protected override IEnumerable<ReactingReaction> Create(Molecule molecule, Molecule reagent)
        {
            if (reagent == Molecules.Permanganate)
                return molecule.GetAtomsInGroup(MoleculeGroup.Alkene).Cast<UnsaturatedFunctionalGroup>()
                    .Select(bond => AddHydroxides(molecule, bond)).Where(reaction => reaction != null);
            return reagent == Molecules.Proton || reagent == Molecules.SulfuricAcid
                ? TakeWater(molecule, reagent)
                : molecule.GetAtomsInGroup(MoleculeGroup.Alkene).Cast<UnsaturatedFunctionalGroup>()
                    .SelectMany(bond => Add(molecule, bond, reagent));
        }

        private static IEnumerable<ReactingReaction> Add(Molecule molecule, UnsaturatedFunctionalGroup bond, Molecule reagent)
        {
            var (first, second) = (CountCarbons(molecule, bond.First), CountCarbons(molecule, bond.Second));
            var ways = new (Atom Charged, Atom Other, int Degree)[] { (bond.First, bond.Second, first), (bond.Second, bond.First, second) }
                .Where(way => way.Degree == System.Math.Max(first, second)).ToList();
            var hydrogen = reagent.GetAtoms().First(atom => atom.GetElement() == Element.Hydrogen);
            var other = reagent.GetAtoms().First(atom => atom.GetElement() != Element.Hydrogen);
            foreach (var (charged, end, degree) in ways)
            {
                var products = Rearrange(molecule, reagent, new[] { (bond.First, bond.Second), (hydrogen, other) }, new[]
                {
                    (bond.First, bond.Second, Bond.BondType.Single), (charged, other, Bond.BondType.Single),
                    (end, hydrogen, Bond.BondType.Single)
                });
                if (products == null) continue;

                var reactants = new[] { molecule, reagent };
                if (reagent == Molecules.Water)
                    yield return Build("hydration", reactants, products, Molecules.Proton, WaterRates[degree] / PureWater / ways.Count,
                        WaterEnergies[degree], WaterHeat);
                else
                    yield return Build("hydrogen_halide_addition", reactants, products, null, BromideRates[degree] / ways.Count *
                        (reagent == Molecules.HydrobromicAcid ? 1 : ChloridePart), HalideEnergy, HalideHeat);
            }
        }

        private static ReactingReaction AddHydroxides(Molecule molecule, UnsaturatedFunctionalGroup bond)
        {
            //Note: hydrogen peroxide only gives the atoms here
            var oxygens = Molecules.HydrogenPeroxide.GetAtoms().Where(atom => atom.GetElement() == Element.Oxygen).ToList();
            var products = Rearrange(molecule, Molecules.HydrogenPeroxide, new[] { (bond.First, bond.Second), (oxygens[0], oxygens[1]) }, new[]
            {
                (bond.First, bond.Second, Bond.BondType.Single), (bond.First, oxygens[0], Bond.BondType.Single),
                (bond.Second, oxygens[1], Bond.BondType.Single)
            });
            if (products == null) return null;
            return Start("dihydroxylation", PermanganateRate, PermanganateEnergy, PermanganateHeat).AddReactant(molecule, 3, 1)
                .AddReactant(Molecules.Permanganate, 2, 1).AddReactant(Molecules.Water, 4, 0).AddProduct(products[0], 3)
                .AddProduct(Molecules.ManganeseDioxide, 2).AddProduct(Molecules.Hydroxide, 2).Build();
        }

        private static IEnumerable<ReactingReaction> TakeWater(Molecule molecule, Molecule acid)
        {
            foreach (var alcohol in molecule.GetAtomsInGroup(MoleculeGroup.Alcohol).Cast<AlcoholFunctionalGroup>())
            {
                if (GetNeighbors(molecule, alcohol.Carbon).Count() != 4) continue;

                var products = Eliminate(molecule, alcohol.Carbon, alcohol.Oxygen);
                if (products == null) continue;
                var degree = alcohol.Degree;
                yield return acid == Molecules.Proton
                    ? Build("dehydration", new[] { molecule }, products, acid, WaterRates[degree] / WaterConstants[degree],
                        WaterEnergies[degree] - WaterHeat, -WaterHeat)
                    : Build("dehydration", new[] { molecule }, products, acid, DryRates[degree], DryEnergies[degree], -WaterHeat);
            }
        }

        /// <summary>
        /// Take a group and a hydrogen of the carbon next to it away. The double bond goes where it has the most carbons around it.
        /// </summary>
        /// <returns> The alkene, and the group with the hydrogen. null if no carbon has a hydrogen for it </returns>
        internal static List<Molecule> Eliminate(Molecule molecule, Atom carbon, Atom leaving)
        {
            var next = GetNeighbors(molecule, carbon).Where(atom => atom.GetElement() == Element.Carbon &&
                    GetNeighbors(molecule, atom).Count() == 4 && FindHydrogen(molecule, atom) != null)
                .OrderByDescending(atom => CountCarbons(molecule, atom)).FirstOrDefault();
            if (next == null) return null;

            var hydrogen = FindHydrogen(molecule, next);
            var parts = formula.Formula.Rearrange(new[] { (formula.Formula)molecule.GetFormula() },
                new[] { (carbon, leaving), (next, hydrogen), (carbon, next) },
                new[] { (carbon, next, Bond.BondType.Double), (leaving, hydrogen, Bond.BondType.Single) });
            return parts.Select(part => Molecule.Builder.Create(true).Structure(part).Build()).ToList();
        }

        private static Atom FindHydrogen(Molecule molecule, Atom atom)
        {
            return GetNeighbors(molecule, atom).FirstOrDefault(other => other.GetElement() == Element.Hydrogen);
        }

        private static int CountCarbons(Molecule molecule, Atom atom)
        {
            return System.Math.Min(3, GetNeighbors(molecule, atom).Count(other => other.GetElement() == Element.Carbon));
        }
    }
}
