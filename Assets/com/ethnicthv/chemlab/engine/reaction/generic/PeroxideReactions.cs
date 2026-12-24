using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.api.reaction;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;

namespace com.ethnicthv.chemlab.engine.reaction.generic
{
    /// <summary>
    /// Hydrogen peroxide breaks up into water and oxygen: very slowly alone, and quickly with a catalyst. What it does as an
    /// oxidant is in <see cref="RedoxReactions"/>. Iron needs nothing here, as it goes back and forth between its two ions.
    /// </summary>
    public sealed class PeroxideReactions : IWaterReactionSource
    {
        private static readonly Equilibrium Decomposition = EnergyEquilibrium.Create(new[] { (Molecules.HydrogenPeroxide, 2) },
            new[] { (Molecules.Water, 2), (Molecules.Oxygen, 1) });

        // The energies are published: https://antoine.frostburg.edu/chem/senese/101/kinetics/faq/Ea-catalyzed-h2o2-decomposition.shtml
        private const double EnergyAlone = 75;
        private const double EnergyWithIodide = 56;
        private const double EnergyWithOxide = 58;

        // Estimated: a closed bottle loses about a percent in a year
        private const double RateAlone = 1.5E-10;

        // For a mole of both in a liter and a second. See the note of iodide in RedoxReactions
        private const double RateWithIodide = 0.0102;

        // Published for the powder of pyrolusite in neutral water as 0.025 for a minute and a millimole of each. Only the summary was
        // read, in one of these two: https://hero.epa.gov/hero/index.cfm/reference/details/reference_id/7780144 and 3725774
        private const double RateWithOxide = 0.42;

        // With more acid than this in moles for a liter, the iodide becomes iodine instead. Estimated
        private const double IodideAcid = 1E-3;

        //Note: larger pieces have less surface than the powder that was measured
        private static readonly double PowderSurface = SolidForm.Powder.GetSurface(Molecules.ManganeseDioxide);

        private static readonly WaterReaction Alone = new(Decomposition, RateAlone, EnergyAlone, _ => 1);

        private static readonly WaterReaction WithIodide = Create(RateWithIodide, EnergyWithIodide,
            mixture => mixture.GetMoles(Molecules.Iodide) / (1 + mixture.GetMoles(Molecules.Proton) / IodideAcid));

        private static readonly WaterReaction WithOxide = Create(RateWithOxide, EnergyWithOxide,
            mixture => mixture.GetSurface(Molecules.ManganeseDioxide) / PowderSurface);

        public IEnumerable<WaterReaction> FindReactions(WaterReactionContext context)
        {
            if (!context.Fluids.Contains(Molecules.HydrogenPeroxide)) yield break;
            if (context.Solids.Contains(Molecules.ManganeseDioxide)) yield return WithOxide;
            else if (context.Fluids.Contains(Molecules.Iodide)) yield return WithIodide;
            else yield return Alone;
        }

        /// <param name="getCatalyst"> How much of the catalyst there is, in moles for a liter </param>
        private static WaterReaction Create(double rate, double activationEnergy, Func<Mixture, double> getCatalyst)
        {
            return new WaterReaction(Copy(), rate, activationEnergy, _ => 1, mixture => 1 / Math.Max(1E-12, getCatalyst(mixture)));
        }

        //Note: the journal tells the reactions apart by their equilibrium
        private static Equilibrium Copy()
        {
            return EnergyEquilibrium.Create(Decomposition.Reactants, Decomposition.Products);
        }
    }
}
