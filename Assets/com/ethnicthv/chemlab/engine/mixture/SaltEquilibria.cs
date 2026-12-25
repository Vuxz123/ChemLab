using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.molecule;

namespace com.ethnicthv.chemlab.engine.mixture
{
    /// <summary>
    /// Finds how the salts of a Mixture can change.
    /// </summary>
    internal static class SaltEquilibria
    {
        // In moles for a liter of water. Salts that dissolve better do not need an exchange
        private const double MaxExchangeSolubility = 0.01;

        /// <summary>
        /// For each salt that is there or that the ions could make: the salt becomes its ions. The least soluble is first.
        /// </summary>
        public static List<Equilibrium> FindDissolutions(ICollection<Molecule> fluids, ICollection<Molecule> solids)
        {
            var salts = solids.Where(solid => solid.IsSalt).ToList();
            var ids = new HashSet<string>(salts.Select(salt => salt.GetFullID()));
            //Note: a proton stays in the water, or in an acid
            foreach (var positive in fluids.Where(ion => ion.GetCharge() > 0 && ion != Molecules.Proton && !AcidFamily.IsHeldIon(ion))
                         .Union(AcidFamily.FindHeldIons(fluids)).Union(MetalComplex.FindHeldIons(fluids)).Union(IonComplex.FindHeldIons(fluids)))
            {
                foreach (var negative in fluids.Where(ion => ion.GetCharge() < 0))
                {
                    //Note: only the hydrogensulfates of the alkali metals and of ammonium crystallize, others stay in the acid
                    if (negative == Molecules.Hydrogensulfate && positive.GetCharge() > 1) continue;
                    var salt = SaltCatalog.Get(positive, negative);
                    if (salt != null && ids.Add(salt.GetFullID())) salts.Add(salt);
                }
            }

            //Note: these ions already hold a hydroxide, so there does not have to be a free one
            foreach (var metal in AcidFamily.FindHeldIons(fluids))
            {
                var hydroxide = SaltCatalog.Get(metal, Molecules.Hydroxide);
                if (ids.Add(hydroxide.GetFullID())) salts.Add(hydroxide);
            }

            return salts.OrderBy(salt => salt.GetSolubility()).Select(salt => CreateDissolution(salt, fluids)).ToList();
        }

        private static Equilibrium CreateDissolution(Molecule salt, ICollection<Molecule> fluids)
        {
            var oxides = salt.Ions.FirstOrDefault(entry => entry.Ion == Molecules.Oxide).Count;
            var reactants = new List<(Molecule, int)> { (salt, 1) };
            var products = salt.Ions.Where(entry => entry.Ion != Molecules.Oxide)
                .Select(entry => (FindSame(entry.Ion, fluids), entry.Count)).ToList();
            //Note: an oxide ion takes a proton from the water, so quicklime gives calcium and hydroxide ions
            if (oxides > 0)
            {
                reactants.Add((Molecules.Water, oxides));
                products.Add((Molecules.Hydroxide, 2 * oxides));
            }

            return new Equilibrium(reactants.ToArray(), products.ToArray(), salt.GetSolubilityProduct, salt.DissolutionEnthalpy);
        }

        /// <summary> Whether it takes water to dissolve this salt </summary>
        public static bool NeedsWater(Equilibrium dissolution)
        {
            return dissolution.Reactants.Length > 1;
        }

        /// <summary>
        /// Whether there is so little hydroxide in water full of this salt that the acids decide how much dissolves.
        /// </summary>
        public static bool IsThinHydroxide(Equilibrium dissolution)
        {
            if (dissolution.Reactants[0].Molecule.GetSolubility() > MaxExchangeSolubility) return false;
            foreach (var (molecule, _) in dissolution.Products)
            {
                if (molecule == Molecules.Hydroxide) return true;
            }

            return false;
        }

        //Note: a Molecule that is not registered can be there as another object
        private static Molecule FindSame(Molecule ion, ICollection<Molecule> fluids)
        {
            if (!ion.IsNovel()) return ion;
            return fluids.FirstOrDefault(fluid => fluid.IsNovel() && fluid.GetFullID() == ion.GetFullID()) ?? ion;
        }

        /// <summary>
        /// A solid salt becomes another one with the same ion, as silver chloride with bromide. There is so little of that
        /// ion in the water that it would take hours to go through it.
        /// </summary>
        public static List<Equilibrium> FindExchanges(List<Equilibrium> dissolutions)
        {
            var slow = dissolutions.Where(salt =>
                salt.Products.Length == 2 && !NeedsWater(salt) && salt.Reactants[0].Molecule.GetSolubility() < MaxExchangeSolubility).ToList();
            return (from old in slow
                from other in slow
                where old != other
                from shared in old.Products
                from same in other.Products
                where shared.Molecule == same.Molecule
                select CreateExchange(old, other, shared.Molecule)).ToList();
        }

        //Note: the old salt dissolves and the other one appears, as many times as it takes to use up the shared ion
        private static Equilibrium CreateExchange(Equilibrium old, Equilibrium other, Molecule shared)
        {
            var (count, leaving) = Split(old, shared);
            var (otherCount, entering) = Split(other, shared);
            var divisor = GetCommonDivisor(count, otherCount);
            var (times, otherTimes) = (otherCount / divisor, count / divisor);
            var (salt, otherSalt) = (old.Reactants[0].Molecule, other.Reactants[0].Molecule);

            return new Equilibrium(new[] { (salt, times), (entering.Molecule, entering.Count * otherTimes) },
                new[] { (leaving.Molecule, leaving.Count * times), (otherSalt, otherTimes) },
                temperature => Math.Pow(salt.GetSolubilityProduct(temperature), times) /
                               Math.Pow(otherSalt.GetSolubilityProduct(temperature), otherTimes),
                times * old.Enthalpy - otherTimes * other.Enthalpy);
        }

        private static (int Count, (Molecule Molecule, int Count) Other) Split(Equilibrium salt, Molecule shared)
        {
            return (salt.Products.First(ion => ion.Molecule == shared).Count,
                salt.Products.First(ion => ion.Molecule != shared));
        }

        private static int GetCommonDivisor(int first, int second)
        {
            return second == 0 ? first : GetCommonDivisor(second, first % second);
        }
    }
}
