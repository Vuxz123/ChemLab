using System.Collections.Generic;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;

namespace com.ethnicthv.chemlab.engine.api.reaction
{
    /// <summary>
    /// What an <see cref="IWaterReactionSource"/> can use to find its reactions.
    /// </summary>
    public sealed class WaterReactionContext
    {
        public readonly ICollection<Molecule> Fluids;
        public readonly ICollection<Molecule> Solids;

        /// <summary>
        /// For each salt that is there or that the ions could make: the salt becomes its ions. The least soluble is first.
        /// </summary>
        public readonly IReadOnlyList<Equilibrium> Dissolutions;

        public WaterReactionContext(ICollection<Molecule> fluids, ICollection<Molecule> solids,
            IReadOnlyList<Equilibrium> dissolutions)
        {
            Fluids = fluids;
            Solids = solids;
            Dissolutions = dissolutions;
        }
    }
}
