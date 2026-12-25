using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.api.reaction;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;

namespace com.ethnicthv.chemlab.engine.reaction.generic
{
    /// <summary>
    /// Finds the metals that take the place of another one in a complex, as zinc in the deep blue one of copper with ammonia. There
    /// are so few free ions in the water that it would take hours to go through them.
    /// </summary>
    public sealed class ComplexRedoxReactions : IWaterReactionSource
    {
        // In moles for a liter. Boiling water holds no ammonia, but the equilibrium constant needs a number
        private const double SmallestGasSolubility = 1E-6;

        // Larger ones make no difference, but are too large to calculate with
        private const double LargestConstant = 1E200;

        private readonly struct Holder
        {
            public readonly Molecule Metal;
            public readonly Molecule Complex;
            public readonly (Molecule Molecule, int Count)[] Held;
            public readonly Func<double, double> GetConstant;
            public readonly double Enthalpy;

            public Holder(MetalComplex complex)
            {
                (Metal, Complex, Enthalpy, GetConstant) = (complex.Metal, complex.Complex, complex.Enthalpy, complex.GetConstant);
                Held = new[] { (Molecules.Ammonia, complex.Count) };
            }

            public Holder(IonComplex complex)
            {
                (Metal, Complex, Held, Enthalpy, GetConstant) = (complex.Metal, complex.Complex, complex.Held, 0, _ => complex.Constant);
            }
        }

        public IEnumerable<WaterReaction> FindReactions(WaterReactionContext context)
        {
            var (fluids, solids) = (context.Fluids, context.Solids);
            if (!solids.Any(solid => solid.IsMetal)) yield break;

            var holders = MetalComplex.FindAll(fluids).Select(complex => new Holder(complex))
                .Concat(IonComplex.All.Where(complex => !complex.HoldsGas).Select(complex => new Holder(complex))).Where(holder => fluids.Contains(holder.Complex)).ToList();
            foreach (var holder in holders)
            {
                foreach (var taker in RedoxCouple.All.Where(couple => couple.Reduced.IsMetal && couple.Oxidized == holder.Metal))
                {
                    foreach (var giver in RedoxCouple.All)
                    {
                        if (!giver.Reduced.IsMetal || !solids.Contains(FindSame(giver.Reduced))) continue;
                        if (taker.Potential > giver.Potential && RedoxReactions.CanReact(taker, giver)) yield return Create(holder, taker, giver);
                    }
                }
            }

            //Note: a Molecule that is not registered can be there as another object
            Molecule FindSame(Molecule molecule)
            {
                if (!molecule.IsNovel()) return molecule;
                return fluids.Concat(solids).FirstOrDefault(other => other.IsNovel() && other.GetFullID() == molecule.GetFullID()) ?? molecule;
            }

            WaterReaction Create(Holder holder, RedoxCouple taker, RedoxCouple giver)
            {
                var (reactants, products) = taker.Join(giver);
                //Note: all the couples have a known energy
                var energy = ReactionEnergy.Find(reactants, products).Value;
                var ions = reactants.First(entry => entry.Molecule == taker.Oxidized).Count;
                var ammonia = ions * holder.Held.FirstOrDefault(part => part.Molecule == Molecules.Ammonia).Count;
                var speed = MetalSpeed.Find(taker, giver);
                var metal = FindSame(giver.Reduced);

                //Note: an Equilibrium compares ammonia to the gas above the water, and counts its energy as the one of the gas
                return new WaterReaction(new Equilibrium(
                        reactants.Select(entry => (entry.Molecule == taker.Oxidized ? holder.Complex : FindSame(entry.Molecule), entry.Count)).ToArray(),
                        products.Select(entry => (FindSame(entry.Molecule), entry.Count))
                            .Concat(holder.Held.Select(part => (part.Molecule, part.Count * ions))).ToArray(),
                        temperature => Math.Min(LargestConstant, RedoxReactions.GetConstant(energy, temperature) /
                                                                 Math.Pow(holder.GetConstant(temperature), ions) /
                                                                 Math.Pow(GetGasSolubility(temperature), ammonia)),
                        energy.Enthalpy - ions * holder.Enthalpy - ammonia * Molecules.Ammonia.GasDissolutionEnthalpy),
                    speed.Rate / ions, speed.ActivationEnergy, getSlowing: mixture => 1 / mixture.GetReach(metal), isOnSurface: true);
            }
        }

        private static double GetGasSolubility(double temperature)
        {
            if (temperature <= Molecules.Ammonia.GetBoilingPoint()) return 1;
            return Math.Max(SmallestGasSolubility, Molecules.Ammonia.GetGasSolubility(temperature));
        }
    }
}
