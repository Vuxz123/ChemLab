using System.Collections.Generic;
using com.ethnicthv.chemlab.engine.api.reaction;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;

namespace com.ethnicthv.chemlab.engine.reaction.generic
{
    /// <summary>
    /// An acid breaks thiosulfate up into sulfur and sulfur dioxide, which makes the water cloudy. Hot sulfite dissolves sulfur and
    /// makes thiosulfate again.
    /// </summary>
    public sealed class SulfurReactions : IWaterReactionSource
    {
        // The energy is measured with students: https://www.scienceinschool.org/wp-content/uploads/2023/11/Issue-65-MicrochemistryRate.pdf.
        // The rate is estimated: a cross under the glass is gone after about half a minute
        private const double AcidRate = 3E-3;
        private const double AcidEnergy = 50;

        // Estimated: it takes about an hour of boiling
        private const double SulfiteRate = 1E-6;
        private const double SulfiteEnergy = 90;

        private static readonly WaterReaction WithAcid = new(EnergyEquilibrium.Create(
            new[] { (Molecules.Thiosulfate, 1), (Molecules.Proton, 2) },
            new[] { (Molecules.Sulfur, 1), (Molecules.SulfurDioxide, 1), (Molecules.Water, 1) }), AcidRate, AcidEnergy);

        private static readonly WaterReaction WithSulfite = new(EnergyEquilibrium.Create(
            new[] { (Molecules.Sulfur, 1), (Molecules.Sulfite, 1) }, new[] { (Molecules.Thiosulfate, 1) }), SulfiteRate, SulfiteEnergy);

        public IEnumerable<WaterReaction> FindReactions(WaterReactionContext context)
        {
            if (context.Fluids.Contains(Molecules.Thiosulfate) && context.Fluids.Contains(Molecules.Proton)) yield return WithAcid;
            if (context.Solids.Contains(Molecules.Sulfur) && context.Fluids.Contains(Molecules.Sulfite)) yield return WithSulfite;
        }
    }
}
