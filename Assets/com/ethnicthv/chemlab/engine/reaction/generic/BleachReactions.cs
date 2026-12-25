using System;
using System.Collections.Generic;
using com.ethnicthv.chemlab.engine.api.reaction;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;

namespace com.ethnicthv.chemlab.engine.reaction.generic
{
    /// <summary>
    /// Bleach breaks down by itself into chlorate and chloride, and a little of it into oxygen. It takes years at room
    /// temperature and hours when it boils.
    /// </summary>
    public sealed class BleachReactions : IWaterReactionSource
    {
        // Published, for a strong base between 15 and 55 degrees and 1 to 6 moles of ions in a liter:
        // https://pubmed.ncbi.nlm.nih.gov/11670917/. The energy and the entropy are the ones of the equation of Eyring there, in J.
        // It depends on the square of the bleach, and salts make it faster. Chlorate is made 8.7 times faster than oxygen
        private const double Enthalpy = 101800;
        private const double Entropy = -56.5;
        private const double Eyring = 2.083E10;
        private const double IonicPart = 0.149;
        private const double ChloratePart = 8.7;

        // In J/(mol.K)
        private const double GasConstant = ReactionEnergy.GasConstant * 1000;

        // How much bleach goes away with a mole of it in a liter, for a second
        private static readonly double Rate = Eyring * ReactionEnergy.StandardTemperature *
                                              Math.Exp(Entropy / GasConstant - Enthalpy / (GasConstant * ReactionEnergy.StandardTemperature));

        // In kJ. The equation of Eyring has the temperature before the exponent too
        private const double ActivationEnergy = Enthalpy / 1000 + ReactionEnergy.GasConstant * ReactionEnergy.StandardTemperature;

        // Three of the bleach for each chlorate, and two for each oxygen
        private static readonly double OxygenRate = Rate / (3 * ChloratePart + 2);

        private static readonly WaterReaction ToChlorate = Create(3, Molecules.Chlorate, OxygenRate * ChloratePart);
        private static readonly WaterReaction ToOxygen = Create(2, Molecules.Oxygen, OxygenRate);

        public IEnumerable<WaterReaction> FindReactions(WaterReactionContext context)
        {
            if (!context.Fluids.Contains(Molecules.Hypochlorite)) yield break;
            yield return ToChlorate;
            yield return ToOxygen;
        }

        private static WaterReaction Create(int count, Molecule product, double rate)
        {
            return new WaterReaction(EnergyEquilibrium.Create(new[] { (Molecules.Hypochlorite, count) },
                    new[] { (product, 1), (Molecules.Chloride, 2) }), rate, ActivationEnergy,
                molecule => molecule == Molecules.Hypochlorite ? 2 : 1,
                mixture => Math.Pow(10, -IonicPart * mixture.GetIonicStrength()), keepsTraces: true);
        }
    }
}
