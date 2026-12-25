using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.api.reaction;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;

namespace com.ethnicthv.chemlab.engine.reaction.generic
{
    /// <summary>
    /// The copper(I) ion does not last in water: one takes the electron of another, as when an acid dissolves the red oxide.
    /// Chloride and bromide hold it, so there copper and copper(II) make it. Iron(III) takes its electron in any case.
    /// </summary>
    public sealed class Copper1Reaction : IWaterReactionSource
    {
        // Estimated, it is over at once
        private const double Rate = 1E4;
        private const double Energy = 40;

        // Estimated, for a mole of iron(III) and of the complex in a liter
        private const double IronRate = 10;

        //Note: there are too few free ions in the water to go through them, so it is written with what holds them
        private static readonly (Molecule Complex, WaterReaction Reaction)[] WithIron = IonComplex.All
            .Where(complex => complex.Metal == Molecules.Copper1Ion).Select(complex => (complex.Complex, CreateWithIron(complex))).ToArray();

        private static readonly WaterReaction Reaction = new(EnergyEquilibrium.Create(
            new[] { (Molecules.Copper1Ion, 2) }, new[] { (Molecules.Copper2Ion, 1), (Molecules.Copper, 1) }), Rate, Energy);

        private static WaterReaction CreateWithIron(IonComplex complex)
        {
            var reactants = new[] { (Molecules.Iron3Ion, 1), (Molecules.Copper1Ion, 1) };
            var products = new[] { (Molecules.Iron2Ion, 1), (Molecules.Copper2Ion, 1) };
            var energy = ReactionEnergy.Find(reactants, products).Value;
            return new WaterReaction(new Equilibrium(new[] { (Molecules.Iron3Ion, 1), (complex.Complex, 1) },
                complex.Held.Concat(products).ToArray(),
                temperature => RedoxReactions.GetConstant(energy, temperature) / complex.GetConstant(temperature),
                energy.Enthalpy - complex.GetFullEnthalpy()), IronRate, Energy);
        }

        public IEnumerable<WaterReaction> FindReactions(WaterReactionContext context)
        {
            if (context.Fluids.Contains(Molecules.Iron3Ion))
            {
                foreach (var (complex, reaction) in WithIron)
                {
                    if (context.Fluids.Contains(complex)) yield return reaction;
                }
            }

            //Note: iodide holds the ion in its solid
            if (context.Solids.Contains(Molecules.CopperIodide)) yield break;
            var isMade = context.Solids.Contains(Molecules.Copper) && context.Fluids.Contains(Molecules.Copper2Ion) &&
                         (context.Fluids.Contains(Molecules.Chloride) || context.Fluids.Contains(Molecules.Bromide));
            if (isMade || context.Fluids.Contains(Molecules.Copper1Ion)) yield return Reaction;
        }
    }
}
