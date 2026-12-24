using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.api.reaction;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;
using com.ethnicthv.chemlab.engine.reaction;

namespace com.ethnicthv.chemlab.engine.reaction.generic
{
    /// <summary>
    /// Chlorine and water make two acids, hydrochloric and hypochlorous acid. Only a part of the chlorine does it, but a base
    /// takes the acids away until all of it is bleach. An acid makes chlorine again.
    /// </summary>
    public sealed class ChlorineReaction : IWaterReactionSource
    {
        // Published: about 20 for each second, and 16 times faster at 30 degrees than at 0
        private const double Rate = 20;
        private const double ActivationEnergy = 64;

        // Chosen. The way back needs three ions and molecules, and it would hardly start with a few of each
        private const double IonOrder = 0.3;

        // In moles for a liter. Boiling water holds none, but the equilibrium constant needs a number
        private const double SmallestSolubility = 1E-6;

        private static readonly ReactionEnergy Energy;
        private static readonly double EnthalpyInWater;
        private static readonly double Constant;

        //Note: found when it is needed, as a Mixture can be there before the acids are registered
        private static AcidPair _acid;

        private static readonly WaterReaction InWater;
        private static readonly WaterReaction InBase;

        public IEnumerable<WaterReaction> FindReactions(WaterReactionContext context)
        {
            var fluids = context.Fluids;
            var goesBack = (fluids.Contains(Molecules.HypochlorousAcid) || fluids.Contains(Molecules.Hypochlorite)) &&
                           fluids.Contains(Molecules.Chloride);
            if (fluids.Contains(Molecules.Chlorine) || goesBack) yield return InWater;
            //Note: the same one, but it does not have to wait until the base has taken the acids
            if (fluids.Contains(Molecules.Chlorine) && fluids.Contains(Molecules.Hydroxide)) yield return InBase;
        }

        static ChlorineReaction()
        {
            var water = new[] { (Molecules.Chlorine, 1), (Molecules.Water, 1) };
            var acids = new[] { (Molecules.HypochlorousAcid, 1), (Molecules.Proton, 1), (Molecules.Chloride, 1) };
            //Note: all of these have a known energy
            Energy = ReactionEnergy.Find(water, acids).Value;
            EnthalpyInWater = Energy.Enthalpy - Molecules.Chlorine.GasDissolutionEnthalpy;
            Constant = Energy.GetEquilibriumConstant(ReactionEnergy.StandardTemperature) /
                       Molecules.Chlorine.GetGasSolubility(ReactionEnergy.StandardTemperature);

            InWater = Create(water, acids, Energy.Enthalpy, GetConstant);

            var hydroxide = new[] { (Molecules.Chlorine, 1), (Molecules.Hydroxide, 2) };
            var bleach = new[] { (Molecules.Hypochlorite, 1), (Molecules.Chloride, 1), (Molecules.Water, 1) };
            InBase = Create(hydroxide, bleach, ReactionEnergy.Find(hydroxide, bleach).Value.Enthalpy,
                temperature => GetConstant(temperature) * GetAcidConstant(temperature) /
                               Math.Pow(Mixture.GetWaterProduct(temperature), 2));
        }

        private static double GetAcidConstant(double temperature)
        {
            _acid ??= AcidPair.All.First(pair => pair.Acid == Molecules.HypochlorousAcid);
            return _acid.GetConstant(temperature);
        }

        //Note: compared to the gas above the water
        private static double GetConstant(double temperature)
        {
            return ReactionEnergy.ChangeConstant(Constant, EnthalpyInWater, temperature) *
                   Math.Max(SmallestSolubility, Molecules.Chlorine.GetGasSolubility(temperature));
        }

        private static WaterReaction Create((Molecule, int)[] reactants, (Molecule, int)[] products, double enthalpy,
            Func<double, double> getConstant)
        {
            return new WaterReaction(new Equilibrium(reactants, products, getConstant, enthalpy), Rate, ActivationEnergy,
                molecule => molecule == Molecules.Proton || molecule == Molecules.Chloride || molecule == Molecules.Hydroxide
                    ? IonOrder
                    : 1);
        }
    }
}
