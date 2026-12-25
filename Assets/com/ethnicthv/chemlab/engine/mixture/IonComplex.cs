using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.molecule;
using com.ethnicthv.chemlab.engine.reaction;

namespace com.ethnicthv.chemlab.engine.mixture
{
    /// <summary>
    /// A metal ion that holds other ions, as the one that makes silver salts dissolve in fixer. Unlike the ones with ammonia, see
    /// <see cref="MetalComplex"/>, the acids do not share what it holds at the same time. It never changes once created.
    /// </summary>
    internal sealed class IonComplex
    {
        public static readonly IonComplex[] All =
        {
            // Thiocyanate makes iron(III) as red as blood, which shows very little of it. From appendix K of OpenStax Chemistry 2e:
            // https://openstax.org/books/chemistry-2e/pages/k-formation-constants-for-complex-ions
            new(Molecules.Iron3Ion, Molecules.IronThiocyanateIon, 890, (Molecules.Thiocyanate, 1)),

            // Both steps together, 10^8.82 and 10^4.85, at 20 degrees:
            // https://chem.libretexts.org/Bookshelves/Analytical_Chemistry/Analytical_Chemistry_Volume_I_(Harvey)/10%3A_Appendix/10.12%3A_Formation_Constants
            new(Molecules.SilverIon, Molecules.SilverThiosulfateIon, 4.7E13, (Molecules.Thiosulfate, 2)),

            // This paper finds two hydroxides for each tartrate, and it has the constant 10^19.14 from Lange's Handbook:
            // https://www.mdpi.com/2075-4701/13/10/1672. That the constant is for just this complex is supposed here
            new(Molecules.Copper2Ion, Molecules.CopperTartrateIon, 1.4E19, (Molecules.Tartrate, 1), (Molecules.Hydroxide, 2)),

            // 10^5.42, from minteq.v4.dat of PHREEQC: https://github.com/usgs-coupled/phreeqc3
            new(Molecules.Copper1Ion, Molecules.DichlorocuprateIon, 2.6E5, (Molecules.Chloride, 2)) { Enthalpy = -1.8 },

            // Estimated, as no source was found: a little more than the one with chloride
            new(Molecules.Copper1Ion, Molecules.DibromocuprateIon, 8E5, (Molecules.Bromide, 2)),

            // Calculated from the rates of both ways, 1.42E6 and 3240, and the enthalpy is measured: Wanat et al., Inorg. Chem. 41, 4
            // (2002), http://www.chemie.uni-muenchen.de/ac/kluefers/homepage/L/kc2/brown_ring2.pdf
            new(Molecules.Iron2Ion, Molecules.IronNitrosylIon, 438, (Molecules.NitricOxide, 1)) { Enthalpy = -11.4 }
        };

        public readonly Molecule Metal;
        public readonly Molecule Complex;

        /// <summary> What the metal holds </summary>
        public readonly (Molecule Molecule, int Count)[] Held;

        /// <summary> The one of the whole formation at 25 degrees, with everything dissolved </summary>
        public readonly double Constant;

        /// <summary> In kJ for a mole. 0 if it was not found, so that the constant is the same at any temperature </summary>
        public double Enthalpy { get; private init; }

        /// <summary> It loses the gas as easily as the water does, so it takes no part in other reactions </summary>
        public bool HoldsGas => Held.Any(part => part.Molecule.IsSolubleGas);

        private IonComplex(Molecule metal, Molecule complex, double constant, params (Molecule, int)[] held)
        {
            Metal = metal;
            Complex = complex;
            Constant = constant;
            Held = held;
        }

        /// <summary> As an <see cref="Equilibrium"/> needs it, where a gas is compared to the one above the water </summary>
        public double GetConstant(double temperature)
        {
            var constant = Constant * Math.Exp(Enthalpy / ReactionEnergy.GasConstant *
                                               (1 / ReactionEnergy.StandardTemperature - 1 / temperature));
            foreach (var (molecule, count) in Held)
            {
                if (molecule.IsSolubleGas) constant *= Math.Pow(molecule.GetGasSolubility(temperature), count);
            }

            return constant;
        }

        /// <summary> With the heat of a gas that dissolves first </summary>
        public double GetFullEnthalpy()
        {
            return Enthalpy + Held.Sum(part => part.Count * part.Molecule.GasDissolutionEnthalpy);
        }

        /// <summary> See <see cref="MetalComplex.FindHeldIons"/> </summary>
        public static IEnumerable<Molecule> FindHeldIons(ICollection<Molecule> fluids)
        {
            return All.Where(complex => fluids.Contains(complex.Complex)).Select(complex => complex.Metal);
        }
    }
}
