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
    /// Finds the solid salts that an acid turns into water and a gas, as marble, and the ones that the gas itself dissolves,
    /// as in lime water. The ions that are already in the water are done with the other acids, see <see cref="AcidFamily"/>.
    /// </summary>
    public sealed class AcidGasReactions : IWaterReactionSource
    {
        // Moles for a cm² and a second with a mole in a liter. Published for calcite by Plummer and others in 1978, as in the
        // database of PHREEQC (k1 and k2): https://github.com/usgs-coupled/phreeqc3. The other salts are taken as the same
        private const double AcidRate = 5.1E-5;
        private const double AcidEnergy = 8.5;
        private const double GasRate = 3.5E-8;
        private const double GasEnergy = 41.7;

        // Compared to a free proton, for a centimeter of the way (see Mixture.GetReach). A weak acid brings its protons to the
        // surface too: calculated from how fast it moves in water, 1E-5 cm² for a second
        private const double WeakAcidPart = 0.0001;

        private static readonly Molecule[] WeakAcids =
            { Molecules.AceticAcid, Molecules.BenzoicAcid, Molecules.Hydrogensulfate };

        // In moles for a liter. Boiling water holds none, but the equilibrium constant needs a number
        private const double SmallestSolubility = 1E-6;

        // The ion takes two protons to give the gas and water, if it has an oxygen for it. With the gas, it gives the other ion twice
        private static readonly (Molecule Ion, Molecule Gas, Molecule OtherIon, int Water)[] Gases =
        {
            (Molecules.Carbonate, Molecules.CarbonDioxide, Molecules.Hydrogencarbonate, 1),
            (Molecules.Sulfite, Molecules.SulfurDioxide, Molecules.Hydrogensulfite, 1),
            (Molecules.Sulfide, Molecules.HydrogenSulfide, Molecules.Hydrogensulfide, 0)
        };

        public IEnumerable<WaterReaction> FindReactions(WaterReactionContext context)
        {
            var (fluids, solids) = (context.Fluids, context.Solids);
            foreach (var (ion, gas, otherIon, water) in Gases)
            {
                var hasAcid = fluids.Contains(Molecules.Proton);
                var hasGas = fluids.Contains(gas);
                if (!hasAcid && !hasGas) continue;

                //Note: these are the ones of the other acids too, or both would work against each other in hot water
                var (first, second) = (FindPair(gas), FindPair(otherIon));

                foreach (var salt in context.Dissolutions)
                {
                    var count = salt.Products.FirstOrDefault(part => part.Molecule == ion).Count;
                    if (count == 0 || !solids.Contains(salt.Reactants[0].Molecule)) continue;

                    if (hasAcid)
                    {
                        yield return Create(salt, ion, count, new[] { (Molecules.Proton, 2) },
                            AddWater(gas, water),
                            temperature => 1 / (first.GetConstant(temperature) * second.GetConstant(temperature) *
                                                GetSolubility(gas, temperature)), AcidRate, AcidEnergy,
                            mixture => GetWeakAcidSlowing(mixture, salt.Reactants[0].Molecule));
                    }

                    if (hasGas)
                    {
                        yield return Create(salt, ion, count, AddWater(gas, water),
                            new[] { (otherIon, 2) },
                            temperature => first.GetConstant(temperature) * GetSolubility(gas, temperature) /
                                           second.GetConstant(temperature), GasRate, GasEnergy, null);
                    }
                }
            }
        }

        private static (Molecule, int)[] AddWater(Molecule gas, int water)
        {
            return water == 0 ? new[] { (gas, 1) } : new[] { (gas, 1), (Molecules.Water, water) };
        }

        //Note: less than 1, as the weak acids make it faster
        private static double GetWeakAcidSlowing(Mixture mixture, Molecule solid)
        {
            double protons = mixture.GetMoles(Molecules.Proton), weak = 0;
            foreach (var acid in WeakAcids) weak += mixture.GetMoles(acid);
            return protons <= 0 || weak <= 0 ? 1 : protons / (protons + WeakAcidPart * mixture.GetReach(solid) * weak);
        }

        private static AcidPair FindPair(Molecule acid)
        {
            return AcidPair.All.First(pair => pair.Acid == acid);
        }

        private static double GetSolubility(Molecule gas, double temperature)
        {
            return Math.Max(SmallestSolubility, gas.GetGasSolubility(temperature));
        }

        /// <param name="others"> What reacts with one of the ions of the salt </param>
        /// <param name="products"> What this gives </param>
        /// <param name="getConstant"> The equilibrium constant of this at a temperature, compared to the gas above the water </param>
        private static WaterReaction Create(Equilibrium salt, Molecule ion, int count, (Molecule, int)[] others,
            (Molecule, int)[] products, Func<double, double> getConstant, double rate, double activationEnergy,
            Func<Mixture, double> getSlowing)
        {
            var solid = salt.Reactants[0].Molecule;
            //Note: all of these have a known energy
            var energy = ReactionEnergy.Find(others.Append((ion, 1)), products).Value;
            var equilibrium = new Equilibrium(salt.Reactants.Concat(Repeat(others)).ToArray(),
                salt.Products.Where(part => part.Molecule != ion).Concat(Repeat(products)).ToArray(),
                temperature => solid.GetSolubilityProduct(temperature) *
                               Math.Pow(getConstant(temperature), count),
                salt.Enthalpy + count * energy.Enthalpy);
            return new WaterReaction(equilibrium, rate, activationEnergy, getSlowing: getSlowing, isOnSurface: true);

            IEnumerable<(Molecule, int)> Repeat((Molecule Molecule, int Count)[] side)
            {
                return side.Select(entry => (entry.Molecule, entry.Count * count));
            }
        }
    }
}
