using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.molecule;
using com.ethnicthv.chemlab.engine.reaction;

namespace com.ethnicthv.chemlab.engine.mixture
{
    /// <summary>
    /// Finds the solid salts that ammonia dissolves by taking their metal, as silver chloride. There is so little of the
    /// metal ion in the water that it would take hours to go through it.
    /// </summary>
    internal static class AmmoniaReactions
    {
        // In moles for a liter. Boiling water holds none, but the equilibrium constant needs a number
        private const double SmallestGasSolubility = 1E-6;

        // In moles for a liter of water. Salts that dissolve better do not need this
        private const double MaxSolubility = 0.01;

        /// <param name="dissolutions"> See <see cref="SaltEquilibria.FindDissolutions"/> </param>
        public static List<Equilibrium> FindAll(List<Equilibrium> dissolutions, ICollection<Molecule> fluids,
            ICollection<Molecule> solids)
        {
            var reactions = new List<Equilibrium>();
            var complexes = MetalComplex.FindAll(fluids);
            if (complexes.Count == 0 && !fluids.Contains(Molecules.Ammonia) && !fluids.Contains(Molecules.Ammonium)) return reactions;

            foreach (var salt in dissolutions)
            {
                var solid = salt.Reactants[0].Molecule;
                if (solid.GetSolubility() > MaxSolubility) continue;

                foreach (var (metal, count) in salt.Products)
                {
                    var complex = MetalComplex.Find(metal);
                    if (complex != null && (complexes.Contains(complex) || solids.Contains(solid)))
                        reactions.Add(Create(salt, complex, count));
                }
            }

            return reactions;
        }

        private static int GetHydroxides(Equilibrium salt)
        {
            return salt.Products.FirstOrDefault(part => part.Molecule == Molecules.Hydroxide).Count;
        }

        /// <summary>
        /// The solid gives its metal to the complex, and its hydroxide to ammonium.
        /// </summary>
        /// <param name="metals"> How many ions of the metal of the complex are in the salt </param>
        private static Equilibrium Create(Equilibrium salt, MetalComplex complex, int metals)
        {
            var solid = salt.Reactants[0].Molecule;
            var hydroxides = GetHydroxides(salt);
            var ammonium = AcidPair.All.First(pair => pair.Acid == Molecules.Ammonium);
            //Note: each ammonium that takes a hydroxide becomes water and ammonia, and the complex can use that one
            var ammonia = complex.Count * metals - hydroxides;

            var reactants = salt.Reactants.Take(1).ToList();
            var products = salt.Products.Where(part => part.Molecule != Molecules.Hydroxide && part.Molecule != complex.Metal).ToList();
            var water = hydroxides - salt.Reactants.Where(part => part.Molecule == Molecules.Water).Sum(part => part.Count);
            Add(Molecules.Ammonium, -hydroxides);
            Add(Molecules.Ammonia, -ammonia);
            Add(Molecules.Water, water);
            Add(complex.Complex, metals);

            var enthalpy = salt.Enthalpy + metals * complex.Enthalpy +
                           hydroxides * (ammonium.Enthalpy - Mixture.WaterEnthalpy);
            //Note: an Equilibrium compares ammonia to the gas above the water, and counts its energy as the one of the gas
            return new Equilibrium(reactants.ToArray(), products.ToArray(),
                temperature => solid.GetSolubilityProduct(temperature) *
                               Math.Pow(complex.GetConstant(temperature), metals) *
                               Math.Pow(ammonium.GetConstant(temperature) / Mixture.GetWaterProduct(temperature), hydroxides) *
                               Math.Pow(GetGasSolubility(temperature), ammonia),
                enthalpy + ammonia * Molecules.Ammonia.GasDissolutionEnthalpy);

            void Add(Molecule molecule, int count)
            {
                if (count > 0) products.Add((molecule, count));
                if (count < 0) reactants.Add((molecule, -count));
            }
        }

        private static double GetGasSolubility(double temperature)
        {
            if (temperature <= Molecules.Ammonia.GetBoilingPoint()) return 1;
            return Math.Max(SmallestGasSolubility, Molecules.Ammonia.GetGasSolubility(temperature));
        }
    }
}
