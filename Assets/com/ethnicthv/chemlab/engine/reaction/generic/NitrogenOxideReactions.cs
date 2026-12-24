using System;
using System.Collections.Generic;
using com.ethnicthv.chemlab.engine.api.reaction;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;

namespace com.ethnicthv.chemlab.engine.reaction.generic
{
    /// <summary>
    /// Nitrogen dioxide and water make nitric and nitrous acid, and a base makes nitrate and nitrite of them. Nitrous acid
    /// slowly becomes nitric acid and nitric oxide. Concentrated nitric acid does not take the brown gas. Nitrite and ammonium
    /// make nitrogen when they are warm, with a little nitrous acid.
    /// </summary>
    public sealed class NitrogenOxideReactions : IWaterReactionSource
    {
        // Published, for a mole of the dissolved gas in a liter, and how much of it water holds under the pure gas:
        // https://www.osti.gov/biblio/6508133
        private const double DioxideRate = 1E8;
        private const double DioxideSolubility = 7E-3;

        // Estimated. It is so fast that it makes no difference
        private const double DioxideEnergy = 20;

        // In moles for a liter, of the acid that kept its proton. Chosen, so that both gases leave at about 6 moles of the acid:
        // the ions are far more active there than their concentration says
        private const double AcidConcentration = 0.05;
        private const double AcidOrder = 5;

        // The energy is published: https://doi.org/10.1021/ic202081z. The rate is estimated: a tenth of a mole in a liter bubbles for
        // some minutes, and a hundredth stays for days. It depends that much on the acid as two of them have to become the gases
        // first, and then two of the brown gas have to meet
        private const double AcidRate = 0.3;
        private const double AcidEnergy = 107;
        private const double NitrousOrder = 4;

        // The heat and entropy of activation are published, 82 kJ and -27 J/K for a pH from 5 to 7, and this is calculated from them:
        // https://www.osti.gov/biblio/379371. It is for a mole of ammonium, nitrite and nitrous acid in a liter
        private const double AmmoniumRate = 1.04E-3;
        private const double AmmoniumEnergy = 84.5;
        private const double LeastAcid = 1E-14;

        // The gas leaves the water before it could go back
        private const double Complete = 1E200;

        private static readonly WaterReaction Dioxide = new(EnergyEquilibrium.Create(
                new[] { (Molecules.NitrogenDioxide, 2), (Molecules.Water, 1) },
                new[] { (Molecules.NitrousAcid, 1), (Molecules.Proton, 1), (Molecules.Nitrate, 1) }),
            DioxideRate * DioxideSolubility * DioxideSolubility, DioxideEnergy, getSlowing: GetSlowing);

        private static readonly WaterReaction NitrousAcid = CreateNitrousAcid();
        private static readonly WaterReaction WithAmmonium = CreateWithAmmonium();

        public IEnumerable<WaterReaction> FindReactions(WaterReactionContext context)
        {
            if (context.Fluids.Contains(Molecules.NitrogenDioxide)) yield return Dioxide;
            if (context.Fluids.Contains(Molecules.NitrousAcid)) yield return NitrousAcid;
            if (context.Fluids.Contains(Molecules.Nitrite) && context.Fluids.Contains(Molecules.Ammonium)) yield return WithAmmonium;
        }

        private static WaterReaction CreateWithAmmonium()
        {
            var reactants = new[] { (Molecules.Ammonium, 1), (Molecules.Nitrite, 1) };
            var products = new[] { (Molecules.Nitrogen, 1), (Molecules.Water, 2) };
            var enthalpy = ReactionEnergy.Find(reactants, products).Value.Enthalpy;
            return new WaterReaction(new Equilibrium(reactants, products, _ => Complete, enthalpy), AmmoniumRate, AmmoniumEnergy,
                getSlowing: mixture => 1 / Math.Max(mixture.GetMoles(Molecules.NitrousAcid), LeastAcid), keepsTraces: true);
        }

        private static WaterReaction CreateNitrousAcid()
        {
            var reactants = new[] { (Molecules.NitrousAcid, 3) };
            var products = new[] { (Molecules.Proton, 1), (Molecules.Nitrate, 1), (Molecules.NitricOxide, 2), (Molecules.Water, 1) };
            //Note: all of these have a known energy
            var enthalpy = ReactionEnergy.Find(reactants, products).Value.Enthalpy;
            return new WaterReaction(new Equilibrium(reactants, products, _ => Complete, enthalpy), AcidRate, AcidEnergy, _ => NitrousOrder,
                keepsTraces: true);
        }

        private static double GetSlowing(Mixture mixture)
        {
            return 1 + Math.Pow(mixture.GetConcentration(Molecules.NitricAcid) / AcidConcentration, AcidOrder);
        }
    }
}
