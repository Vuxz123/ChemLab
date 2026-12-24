using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.api;
using com.ethnicthv.chemlab.engine.api.molecule.group;
using com.ethnicthv.chemlab.engine.api.reaction;
using com.ethnicthv.chemlab.engine.molecule;
using com.ethnicthv.chemlab.engine.molecule.group.functional;

namespace com.ethnicthv.chemlab.engine.reaction.generic
{
    /// <summary>
    /// Bromine and chlorine open a double bond and stay on both of its carbons, so bromine water loses its color.
    /// </summary>
    public sealed class HalogenAddition : OrganicReaction
    {
        // Estimated. In water it is over as soon as they are mixed
        private const double Rate = 3E5;

        // Published for simple alkenes and bromine in water: 8 to 11 kcal
        private const double Energy = 40;

        // In kJ for a mole, from the energies of ethylene and its products
        private const double BromineHeat = -122;
        private const double ChlorineHeat = -185;

        protected override IEnumerable<(Molecule Molecule, Molecule Reagent)> FindPairs(ReactionContext context)
        {
            foreach (var alkene in GetMembers(context, MoleculeGroup.Alkene))
            {
                if (context.ContainsMolecule(Molecules.Bromine)) yield return (alkene, Molecules.Bromine);
                if (context.ContainsMolecule(Molecules.Chlorine)) yield return (alkene, Molecules.Chlorine);
            }
        }

        protected override IEnumerable<ReactingReaction> Create(Molecule molecule, Molecule reagent)
        {
            var halogens = reagent.GetAtoms();
            foreach (var bond in molecule.GetAtomsInGroup(MoleculeGroup.Alkene).Cast<UnsaturatedFunctionalGroup>())
            {
                var products = Rearrange(molecule, reagent, new[] { (bond.First, bond.Second), (halogens[0], halogens[1]) }, new[]
                {
                    (bond.First, bond.Second, Bond.BondType.Single), (bond.First, halogens[0], Bond.BondType.Single),
                    (bond.Second, halogens[1], Bond.BondType.Single)
                });
                if (products == null) continue;
                yield return Build("halogen_addition", new[] { molecule, reagent }, products, null, Rate, Energy,
                    reagent == Molecules.Bromine ? BromineHeat : ChlorineHeat);
            }
        }
    }
}
