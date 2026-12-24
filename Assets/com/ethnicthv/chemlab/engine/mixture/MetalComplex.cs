using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.molecule;
using com.ethnicthv.chemlab.engine.reaction;

namespace com.ethnicthv.chemlab.engine.mixture
{
    /// <summary>
    /// A metal ion that holds molecules of ammonia, as the deep blue one of copper. As with the acids, only the equilibrium
    /// matters. It never changes once created.
    /// </summary>
    internal sealed class MetalComplex
    {
        //Note: the constants are from appendix K of OpenStax Chemistry 2e, the heats are rounded
        private static readonly MetalComplex[] All =
        {
            new(Molecules.Copper2Ion, 4, Molecules.TetraamminecopperIon, 1.7E13, -92),
            new(Molecules.SilverIon, 2, Molecules.DiamminesilverIon, 1.7E7, -56),
            new(Molecules.NickelIon, 6, Molecules.HexaamminenickelIon, 2E8, -109),
            //Note: this one is the usual value of textbooks, but it was not compared to a source
            new(Molecules.ZincIon, 4, Molecules.TetraamminezincIon, 2.9E9, -62)
        };

        public readonly Molecule Metal;
        public readonly Molecule Complex;

        /// <summary> How many molecules of ammonia it holds </summary>
        public readonly int Count;

        /// <summary> In kJ for a mole, with ammonia that is in the water </summary>
        public readonly double Enthalpy;

        private readonly double _constant;

        /// <param name="constant"> The one of the whole formation, with concentrations in water at 25 degrees </param>
        private MetalComplex(Molecule metal, int count, Molecule complex, double constant, double enthalpy)
        {
            Metal = metal;
            Count = count;
            Complex = complex;
            Enthalpy = enthalpy;
            _constant = constant;
        }

        /// <summary>
        /// The ones that are in the Mixture or that it could make.
        /// </summary>
        public static List<MetalComplex> FindAll(ICollection<Molecule> fluids)
        {
            var hasAmmonia = fluids.Contains(Molecules.Ammonia) || fluids.Contains(Molecules.Ammonium);
            return All.Where(complex => fluids.Contains(complex.Complex) ||
                                        (hasAmmonia && fluids.Contains(complex.Metal))).ToList();
        }

        /// <summary>
        /// The metal ions that are in a complex. There is nearly nothing left of them in the water, but they can still make
        /// a solid.
        /// </summary>
        public static IEnumerable<Molecule> FindHeldIons(ICollection<Molecule> fluids)
        {
            return All.Where(complex => fluids.Contains(complex.Complex)).Select(complex => complex.Metal);
        }

        public static MetalComplex Find(Molecule metal)
        {
            return All.FirstOrDefault(complex => complex.Metal == metal);
        }

        /// <param name="temperature"> in kelvins </param>
        public double GetConstant(double temperature)
        {
            return ReactionEnergy.ChangeConstant(_constant, Enthalpy, temperature);
        }
    }
}
