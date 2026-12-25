using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.api.reaction;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;

namespace com.ethnicthv.chemlab.engine.reaction.generic
{
    /// <summary>
    /// Finds the metal ions that hold other ions, and the solid salts that dissolve because of it, as silver bromide in fixer.
    /// </summary>
    public sealed class ComplexReactions : IWaterReactionSource
    {
        // In moles for a liter of water. Salts that dissolve better do not need a reaction of their own
        private const double MaxSolubility = 0.01;

        public IEnumerable<WaterReaction> FindReactions(WaterReactionContext context)
        {
            var (fluids, solids) = (context.Fluids, context.Solids);
            foreach (var complex in IonComplex.All)
            {
                var hasComplex = fluids.Contains(complex.Complex);
                //Note: a salt can have the hydroxide that the complex needs
                if (!hasComplex && !fluids.Contains(complex.Held[0].Molecule)) continue;

                if (hasComplex || fluids.Contains(complex.Metal) && complex.Held.All(part => fluids.Contains(part.Molecule)))
                    yield return new WaterReaction(new Equilibrium(complex.Held.Prepend((complex.Metal, 1)).ToArray(),
                        new[] { (complex.Complex, 1) }, complex.GetConstant, complex.GetFullEnthalpy()));
                if (complex.HoldsGas) continue;

                foreach (var salt in context.Dissolutions)
                {
                    var solid = salt.Reactants[0].Molecule;
                    var metals = salt.Products.FirstOrDefault(part => part.Molecule == complex.Metal).Count;
                    if (metals == 0 || solid.GetSolubility() > MaxSolubility || !hasComplex && !solids.Contains(solid)) continue;
                    yield return new WaterReaction(Create(salt, complex, metals));
                }
            }
        }

        //Note: there is so little of the metal ion in the water that it would take hours to go through it
        private static Equilibrium Create(Equilibrium salt, IonComplex complex, int metals)
        {
            var balance = new Dictionary<Molecule, int>();
            foreach (var (molecule, count) in salt.Reactants) Add(molecule, -count);
            foreach (var (molecule, count) in salt.Products) Add(molecule, count);
            Add(complex.Metal, -metals);
            foreach (var (molecule, count) in complex.Held) Add(molecule, -count * metals);
            Add(complex.Complex, metals);

            var solid = salt.Reactants[0].Molecule;
            return new Equilibrium(balance.Where(entry => entry.Value < 0).Select(entry => (entry.Key, -entry.Value)).ToArray(),
                balance.Where(entry => entry.Value > 0).Select(entry => (entry.Key, entry.Value)).ToArray(),
                temperature => solid.GetSolubilityProduct(temperature) * Math.Pow(complex.Constant, metals), salt.Enthalpy);

            void Add(Molecule molecule, int count) => balance[molecule] = balance.GetValueOrDefault(molecule) + count;
        }
    }
}
