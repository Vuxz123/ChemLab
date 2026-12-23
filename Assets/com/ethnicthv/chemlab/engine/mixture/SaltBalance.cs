using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.molecule;

namespace com.ethnicthv.chemlab.engine.mixture
{
    /// <summary>
    /// A salt with its dissolved ions, as the Molecules that a Mixture has. It never changes once created.
    /// </summary>
    internal sealed class SaltBalance
    {
        private const int BisectionSteps = 60;

        // [H+][OH-] in water
        private const double WaterProduct = 1E-14;

        public readonly Molecule Salt;
        public readonly double Solubility;

        /// <summary> The ions, and the water of the crystals if there is some </summary>
        public readonly Molecule[] Parts;

        public readonly int[] Counts;

        private SaltBalance(Molecule salt, Molecule[] parts, int[] counts)
        {
            Salt = salt;
            Solubility = salt.GetSolubility();
            Parts = parts;
            Counts = counts;
        }

        /// <summary>
        /// The salts that are there or that the ions could make, the least soluble first.
        /// </summary>
        public static List<SaltBalance> FindAll(ICollection<Molecule> fluids, ICollection<Molecule> solids)
        {
            var salts = solids.Where(solid => solid.IsSalt).ToList();
            var ids = new HashSet<string>(salts.Select(salt => salt.GetFullID()));
            //Note: a proton stays in the water, or in an acid
            foreach (var positive in fluids.Where(ion => ion.GetCharge() > 0 && ion != Molecules.Proton))
            {
                foreach (var negative in fluids.Where(ion => ion.GetCharge() < 0))
                {
                    var salt = SaltCatalog.Get(positive, negative);
                    if (salt != null && ids.Add(salt.GetFullID())) salts.Add(salt);
                }
            }

            return salts.Select(salt => Create(salt, fluids)).OrderBy(balance => balance.Solubility).ToList();
        }

        private static SaltBalance Create(Molecule salt, ICollection<Molecule> fluids)
        {
            return new SaltBalance(salt, salt.Ions.Select(entry => FindSame(entry.Ion, fluids)).ToArray(),
                salt.Ions.Select(entry => entry.Count).ToArray());
        }

        //Note: a Molecule that is not registered can be there as another object
        private static Molecule FindSame(Molecule ion, ICollection<Molecule> fluids)
        {
            if (!ion.IsNovel()) return ion;
            return fluids.FirstOrDefault(fluid => fluid.IsNovel() && fluid.GetFullID() == ion.GetFullID()) ?? ion;
        }

        /// <summary>
        /// How much of the salt can still be made of what is dissolved.
        /// </summary>
        public double GetPossibleMoles(Mixture mixture)
        {
            var possible = double.MaxValue;
            for (var i = 0; i < Parts.Length; i++)
            {
                possible = Math.Min(possible, mixture.GetMoles(Parts[i]) / (double)Counts[i]);
            }

            return possible;
        }

        /// <summary>
        /// How much of the salt has to dissolve until the water is full of it, negative if there is already too much.
        /// </summary>
        /// <param name="waterVolume"> in liters for a liter of the Mixture, more than 0 </param>
        public double FindMolesToDissolve(Mixture mixture, double waterVolume)
        {
            var solid = mixture.GetMoles(Salt);
            var isTooMuch = GetIonProduct(mixture, waterVolume, 0) > Salt.SolubilityProduct;
            if (!isTooMuch && (solid <= 0 || GetIonProduct(mixture, waterVolume, solid) <= Salt.SolubilityProduct))
                return solid;

            double low = isTooMuch ? -GetPossibleMoles(mixture) : 0;
            double high = isTooMuch ? 0 : solid;
            for (var i = 0; i < BisectionSteps; i++)
            {
                var middle = (low + high) / 2;
                if (GetIonProduct(mixture, waterVolume, middle) > Salt.SolubilityProduct) high = middle;
                else low = middle;
            }

            return (low + high) / 2;
        }

        private double GetIonProduct(Mixture mixture, double waterVolume, double dissolved)
        {
            var product = 1.0;
            for (var i = 0; i < Parts.Length; i++)
            {
                if (!Parts[i].IsIon()) continue;

                var concentration = GetConcentration(mixture, Parts[i], waterVolume, Counts[i] * dissolved);
                for (var n = 0; n < Counts[i]; n++) product *= concentration;
            }

            return product;
        }

        /// <summary>
        /// The concentration of an ion in the water after some moles were added to it.
        /// </summary>
        public static double GetConcentration(Mixture mixture, Molecule ion, double waterVolume, double added)
        {
            var concentration = (mixture.GetMoles(ion) + added) / waterVolume;
            if (ion != Molecules.Hydroxide) return Math.Max(0, concentration);

            //Note: an acid takes the hydroxide away, so a hydroxide dissolves in it
            var free = concentration - mixture.GetMoles(Molecules.Proton) / waterVolume;
            var root = Math.Sqrt(free * free + 4 * WaterProduct);
            return free > 0 ? (free + root) / 2 : 2 * WaterProduct / (root - free);
        }
    }
}
