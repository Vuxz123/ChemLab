using System.Collections.Generic;
using com.ethnicthv.chemlab.engine.api.reaction;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;

namespace com.ethnicthv.chemlab.engine.reaction.generic
{
    /// <summary>
    /// Finds the solid hydroxides that a strong base dissolves, as the ones of zinc, aluminum, chromium and lead. An acid takes the hydroxide
    /// away, so it makes the solid again. Ammonia is too weak for it.
    /// </summary>
    public sealed class AmphotericReactions : IWaterReactionSource
    {
        //Note: the constants are the ones of the whole complex, made from the metal ion. The one of zinc is from appendix K of
        //OpenStax Chemistry 2e, the ones of chromium and lead from https://www.webassign.net/trochemistry2/a-2-c.pdf. The one of
        //aluminum is the usual value of textbooks, but it was not compared to a source
        private static readonly (Molecule Metal, Molecule Complex, int Count, double Constant)[] Complexes =
        {
            (Molecules.ZincIon, Molecules.Zincate, 4, 2E15),
            (Molecules.AluminumIon, Molecules.Aluminate, 4, 1.1E33),
            (Molecules.ChromiumIon, Molecules.Chromite, 4, 8E29), (Molecules.LeadIon, Molecules.Plumbite, 3, 8E13)
        };

        public IEnumerable<WaterReaction> FindReactions(WaterReactionContext context)
        {
            var (fluids, solids) = (context.Fluids, context.Solids);
            foreach (var (metal, complex, count, constant) in Complexes)
            {
                var hasComplex = fluids.Contains(complex);
                if (!hasComplex && !fluids.Contains(Molecules.Hydroxide)) continue;

                var solid = SaltCatalog.Get(metal, Molecules.Hydroxide);
                if (hasComplex || solids.Contains(solid)) 
                    yield return new WaterReaction(Create(solid, metal, complex, count, constant));
            }
        }

        private static Equilibrium Create(Molecule solid, Molecule metal, Molecule complex, int count, double constant)
        {
            //Note: the solid has the rest of the hydroxide already. The heat is small, and it is not counted
            return new Equilibrium(new[] { (solid, 1), (Molecules.Hydroxide, count - metal.GetCharge()) }, new[] { (complex, 1) },
                temperature => solid.GetSolubilityProduct(temperature) * constant, 0);
        }
    }
}
