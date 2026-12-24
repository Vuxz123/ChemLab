using System.Collections.Generic;
using com.ethnicthv.chemlab.engine.api.reaction;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;

namespace com.ethnicthv.chemlab.engine.reaction.generic
{
    /// <summary>
    /// A base takes the color of bromine and iodine, as they become their ion and bromate or iodate. An acid makes them again.
    /// Chlorine becomes bleach instead, see <see cref="ChlorineReaction"/>. Iodine becomes hypoiodite at once, and iodate later.
    /// </summary>
    public sealed class HalogensInBase : IWaterReactionSource
    {
        // Estimated: the color is gone after some seconds
        private const double RateInBase = 10;
        private const double Energy = 50;

        // For a mole of everything in a liter and a second. It depends on the square of the acid. The one of iodate is published:
        // https://pubs.rsc.org/en/content/articlelanding/2000/cp/b003606o. The one of bromate was not compared to a source
        private const double IodateRate = 4.2E8;
        private const double BromateRate = 2;

        // Estimated: it takes minutes in a strong base. Only the one of neutral water was found, which is much faster
        private const double HypoioditeRate = 0.1;

        private static readonly WaterReaction Hypoiodite = new(EnergyEquilibrium.Create(
            new[] { (Molecules.Iodine, 1), (Molecules.Hydroxide, 2) },
            new[] { (Molecules.Iodide, 1), (Molecules.Hypoiodite, 1), (Molecules.Water, 1) }));

        private static readonly WaterReaction HypoioditeToIodate = new(EnergyEquilibrium.Create(
            new[] { (Molecules.Hypoiodite, 3) }, new[] { (Molecules.Iodide, 2), (Molecules.Iodate, 1) }), HypoioditeRate, Energy,
            molecule => molecule == Molecules.Hypoiodite ? 2 : 1);

        private static readonly (Molecule Halogen, Molecule Oxide, WaterReaction InBase, WaterReaction InAcid)[] All =
        {
            Create(Molecules.Iodine, Molecules.Iodide, Molecules.Iodate, IodateRate, 2),
            Create(Molecules.Bromine, Molecules.Bromide, Molecules.Bromate, BromateRate, 1)
        };

        public IEnumerable<WaterReaction> FindReactions(WaterReactionContext context)
        {
            var hasHypoiodite = context.Fluids.Contains(Molecules.Hypoiodite);
            if (hasHypoiodite) yield return HypoioditeToIodate;
            if (hasHypoiodite || context.Fluids.Contains(Molecules.Iodine) && context.Fluids.Contains(Molecules.Hydroxide))
                yield return Hypoiodite;

            foreach (var (halogen, oxide, inBase, inAcid) in All)
            {
                if (halogen != Molecules.Iodine && context.Fluids.Contains(halogen) && context.Fluids.Contains(Molecules.Hydroxide)) yield return inBase;
                if (context.Fluids.Contains(oxide) && context.Fluids.Contains(Molecules.Proton)) yield return inAcid;
            }
        }

        /// <param name="ionOrder"> How much the way back depends on the ion </param>
        private static (Molecule, Molecule, WaterReaction, WaterReaction) Create(Molecule halogen, Molecule ion, Molecule oxide,
            double acidRate, double ionOrder)
        {
            var inBase = EnergyEquilibrium.Create(new[] { (halogen, 3), (Molecules.Hydroxide, 6) },
                new[] { (ion, 5), (oxide, 1), (Molecules.Water, 3) });
            var inAcid = EnergyEquilibrium.Create(new[] { (oxide, 1), (ion, 5), (Molecules.Proton, 6) },
                new[] { (halogen, 3), (Molecules.Water, 3) });
            return (halogen, oxide, new WaterReaction(inBase, RateInBase, Energy),
                new WaterReaction(inAcid, acidRate, Energy,
                    molecule => molecule == Molecules.Proton ? 2 : molecule == ion ? ionOrder : 1));
        }
    }
}
