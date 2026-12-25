using System;
using System.Collections.Generic;
using com.ethnicthv.chemlab.engine.api.reaction;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;

namespace com.ethnicthv.chemlab.engine.reaction.generic
{
    /// <summary>
    /// Iron(III) takes hydroxide out of hot water and becomes a red-brown colloid, as when its chloride is poured into boiling water.
    /// The acid that it makes stops it. Salts and bases take the charge off the pieces, so that they stick together and sink.
    /// </summary>
    public sealed class ColloidReactions : IWaterReactionSource
    {
        // The iron ion with a hydroxide makes it, and there is more of that ion with less acid. The energy is the one of the first
        // crystals from 80 to 100 degrees, 129 kJ, with the heat of losing the proton, 43.5 kJ. Of the paper only the summary was read:
        // https://www.sciencedirect.com/science/article/abs/pii/S0009254116304867. The rate is estimated: boiling water is
        // red-brown after about half a minute
        private const double Rate = 1.45E-7;
        private const double Energy = 172.5;
        private const double Acid = 0.01;

        // In kelvins. Colder water stays clear for weeks, so it is not worth to calculate
        private const float Coldest = 323;

        // Estimated: a colloid with salt becomes cloudy within some seconds
        private const double SinkingRate = 0.05;
        private const double MostSinking = 10;

        // In moles for a liter, from where on salts make it sink. Ions with two charges do that with far less, as Schulze and Hardy found.
        // The numbers are estimated
        private const double SingleCharge = 0.05;
        private const double DoubleCharge = 0.0003;
        private const double Base = 1E-6;

        private static readonly (Molecule, int)[] Iron = { (Molecules.Iron3Ion, 1), (Molecules.Water, 3) };
        private static readonly WaterReaction Growing = CreateGrowing();

        private static readonly WaterReaction Sinking = new(new Equilibrium(new[] { (Molecules.IronHydroxideColloid, 1) },
                new[] { (Molecules.IronTrihydroxide, 1) }, _ => double.MaxValue, 0), SinkingRate, 0,
            getSlowing: mixture => 1 / GetSinking(mixture), keepsTraces: true);

        public IEnumerable<WaterReaction> FindReactions(WaterReactionContext context)
        {
            var fluids = context.Fluids;
            if (!fluids.Contains(Molecules.Water)) yield break;
            var hasColloid = fluids.Contains(Molecules.IronHydroxideColloid);
            if (hasColloid || fluids.Contains(Molecules.Iron3Ion) || fluids.Contains(Molecules.IronHydroxideIon)) yield return Growing;
            if (hasColloid) yield return Sinking;
        }

        private static WaterReaction CreateGrowing()
        {
            //Note: the pieces have nearly the energy of the solid
            var energy = ReactionEnergy.Find(Iron, new[] { (Molecules.IronTrihydroxide, 1), (Molecules.Proton, 3) }).Value;
            var equilibrium = new Equilibrium(Iron, new[] { (Molecules.IronHydroxideColloid, 1), (Molecules.Proton, 3) },
                temperature => RedoxReactions.GetConstant(energy, temperature), energy.Enthalpy);
            return new WaterReaction(equilibrium, Rate, Energy, getSlowing: mixture =>
                mixture.GetTemperature() < Coldest ? double.PositiveInfinity : Math.Max(1E-3, mixture.GetMoles(Molecules.Proton) / Acid));
        }

        // How much faster than just at the limit, nearly 0 below it
        private static double GetSinking(Mixture mixture)
        {
            var salt = 0.0;
            foreach (var (molecule, moles) in mixture.GetMixtureComposition())
            {
                if (moles <= 0 || !molecule.IsIon()) continue;
                //Note: chloride and the like are counted by the metal ions that came with them, as the acid and the iron salt do not harm it
                if (molecule.GetCharge() < -1) salt += moles / DoubleCharge;
                else if (molecule == Molecules.Hydroxide) salt += moles / Base;
                else if (molecule.GetCharge() > 0 && molecule != Molecules.Proton && molecule != Molecules.Iron3Ion && molecule != Molecules.IronHydroxideIon)
                    salt += moles * molecule.GetCharge() / SingleCharge;
            }

            return salt < 1 ? 1E-12 : Math.Min(salt, MostSinking);
        }
    }
}
