using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.api.element;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;

namespace com.ethnicthv.chemlab.engine.reaction.generic
{
    /// <summary>
    /// How fast a metal dissolves, in moles of it for a cm² and a second at 25 degrees, with a mole of each other reactant in a
    /// liter. The energy cannot tell this, so it is measured where possible.
    /// </summary>
    internal readonly struct MetalSpeed
    {
        // Measured without stirring in hydrochloric acid of about a mole for a liter. Magnesium was measured from 0.1 to 1.1
        // moles, so the order is known. For the others it is not, and taken as 1:
        // magnesium https://preserve.lehigh.edu/system/files/derivatives/coverpage/439373.pdf
        // zinc https://pmc.ncbi.nlm.nih.gov/articles/PMC11920969/
        // steel https://pmc.ncbi.nlm.nih.gov/articles/PMC8569179
        // aluminum https://pmc.ncbi.nlm.nih.gov/articles/PMC6720888/
        private static readonly Dictionary<Element, MetalSpeed> InAcid = new()
        {
            { Element.Magnesium, new MetalSpeed(2E-5, 17, 2) },
            { Element.Zinc, new MetalSpeed(6.5E-9, 26) },
            { Element.Iron, new MetalSpeed(8.7E-9, 42) },
            { Element.Aluminum, new MetalSpeed(2.4E-9, 47) }
        };

        // The most that an acid gives magnesium, for a centimeter of the way: half of how fast protons move in water, 9.3E-5 cm² for a
        // second. In a strong acid the bubbles already stir more than a rod does, so only a thin one gets faster by stirring
        private const double AcidReach = 4.65E-8;

        // Estimated from the ones above: the other metals are faster the more energy the reaction gives
        private const double OtherAcidRate = 2E-9;
        private const double OtherAcidEnergy = 40;

        // Measured with foils and plates in NaOH, read from the figures of https://www.scielo.br/j/bjce/a/P4rxjKkSHPxhBNSvLC9tHLQ/
        private static readonly MetalSpeed AluminumInBase = new(1.3E-7, 53);

        // Estimated, there was no measurement to be found. It is known to be much slower than aluminum
        private static readonly MetalSpeed ZincInBase = new(3E-10, 50);

        // Estimated: a piece of calcium of some millimeters is gone after a few minutes in water
        private static readonly MetalSpeed InWater = new(1E-5, 40);

        // An ion that takes the place of the metal reacts as soon as it gets there, so this one is for a centimeter of the way,
        // see Mixture.GetReach. Calculated from the speed at which ions move in water, 7E-6 cm² for a second
        private static readonly MetalSpeed WithIon = new(7E-9, 20);

        // Estimated: concentrated nitric acid dissolves a copper coin in some minutes. The energy and the speeds of the couples
        // give the others
        private const double OxidizingAcidRate = 1.2E-5;

        // Compared to a metal without a layer of oxide. Chosen
        private const double OxideLayerSpeed = 0.02;

        public readonly double Rate;

        /// <summary> In kJ for a mole </summary>
        public readonly double ActivationEnergy;

        /// <summary> How much the speed depends on the concentration of what takes the electrons </summary>
        public readonly double Order;

        private MetalSpeed(double rate, double activationEnergy, double order = 1)
        {
            Rate = rate;
            ActivationEnergy = activationEnergy;
            Order = order;
        }

        /// <summary>
        /// For magnesium, which waits for the acid: how many times slower it is than it was measured, less than 1 if it is stirred.
        /// </summary>
        /// <returns> null if the metal itself is slower than what gets to it </returns>
        public static Func<Mixture, double> GetSlowing(RedoxCouple taker, RedoxCouple giver)
        {
            if (taker != RedoxCouple.Hydrogen || giver.Reduced != Molecules.Magnesium) return null;
            var rate = InAcid[Element.Magnesium].Rate;
            return mixture =>
            {
                var still = rate * mixture.GetMoles(Molecules.Proton);
                return still <= 0 ? 1 : still / Math.Max(still, AcidReach * mixture.GetReachOfStirring());
            };
        }

        /// <param name="giver"> The one of the metal </param>
        public static MetalSpeed Find(RedoxCouple taker, RedoxCouple giver)
        {
            var metal = giver.Reduced.GetAtoms()[0].GetElement();
            var strength = Math.Pow(10, taker.Potential - giver.Potential);
            if (giver.NeedsBase) return metal == Element.Aluminum ? AluminumInBase : ZincInBase;
            if (taker == RedoxCouple.Water) return InWater;
            if (taker == RedoxCouple.Hydrogen)
                return InAcid.TryGetValue(metal, out var speed) ? speed : new MetalSpeed(OtherAcidRate * strength, OtherAcidEnergy);

            var layer = metal == Element.Aluminum ? OxideLayerSpeed : 1;
            //Note: these acids are not at the end of their energy, so it makes a difference
            if (taker.GivesGas)
                return new MetalSpeed(OxidizingAcidRate * strength * taker.Speed * layer, taker.ActivationEnergy, taker.Order);
            return new MetalSpeed(WithIon.Rate * layer, WithIon.ActivationEnergy);
        }
    }
}
