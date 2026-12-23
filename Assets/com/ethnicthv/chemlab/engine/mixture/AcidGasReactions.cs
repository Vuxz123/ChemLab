using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.molecule;
using com.ethnicthv.chemlab.engine.reaction;

namespace com.ethnicthv.chemlab.engine.mixture
{
    /// <summary>
    /// Finds the ions that an acid turns into water and a gas, as carbonate. They react in the water and in a solid salt.
    /// </summary>
    internal static class AcidGasReactions
    {
        // As fast as they meet
        private const double DissolvedRate = 1000;

        // Marble takes about a minute in a strong acid
        private const double SolidRate = 0.05;
        private const double ActivationEnergy = 30;

        // The ion takes as many protons as it has charges, and gives one molecule of water for each two
        private static readonly (Molecule Ion, Molecule Gas)[] Gases = { (Molecules.Carbonate, Molecules.CarbonDioxide) };

        /// <param name="dissolutions"> See <see cref="SaltEquilibria.FindDissolutions"/> </param>
        public static IEnumerable<WaterReaction> FindAll(List<Equilibrium> dissolutions, ICollection<Molecule> fluids,
            ICollection<Molecule> solids)
        {
            if (!fluids.Contains(Molecules.Proton)) yield break;

            foreach (var (ion, gas) in Gases)
            {
                var protons = -ion.GetCharge();
                //Note: all of these have a known energy
                var energy = ReactionEnergy.Find(new[] { (ion, 1), (Molecules.Proton, protons) },
                    new[] { (gas, 1), (Molecules.Water, protons / 2) }).Value;

                if (fluids.Contains(ion))
                    yield return Create(new[] { (ion, 1) }, Array.Empty<(Molecule, int)>(), 1, energy.GetEquilibriumConstant,
                        energy.Enthalpy, DissolvedRate);

                foreach (var salt in dissolutions)
                {
                    var solid = salt.Reactants[0].Molecule;
                    var count = salt.Products.FirstOrDefault(part => part.Molecule == ion).Count;
                    if (count == 0 || !solids.Contains(solid)) continue;

                    yield return Create(salt.Reactants, salt.Products.Where(part => part.Molecule != ion), count,
                        temperature => solid.GetSolubilityProduct(temperature) *
                                       Math.Pow(energy.GetEquilibriumConstant(temperature), count),
                        salt.Enthalpy + count * energy.Enthalpy, SolidRate);
                }

                WaterReaction Create(IEnumerable<(Molecule, int)> source, IEnumerable<(Molecule, int)> rest, int count,
                    Func<double, double> getConstant, double enthalpy, double rate)
                {
                    var equilibrium = new Equilibrium(source.Append((Molecules.Proton, count * protons)).ToArray(),
                        rest.Append((gas, count)).Append((Molecules.Water, count * protons / 2)).ToArray(), getConstant,
                        enthalpy);
                    return new WaterReaction(equilibrium, rate, ActivationEnergy);
                }
            }
        }
    }
}
