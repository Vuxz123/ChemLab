using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.molecule;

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
            new(Molecules.Copper2Ion, Molecules.CopperTartrateIon, 1.4E19, (Molecules.Tartrate, 1), (Molecules.Hydroxide, 2))
        };

        public readonly Molecule Metal;
        public readonly Molecule Complex;

        /// <summary> What the metal holds </summary>
        public readonly (Molecule Molecule, int Count)[] Held;

        /// <summary> The one of the whole formation. The heats were not found, so it is the same at any temperature </summary>
        public readonly double Constant;

        private IonComplex(Molecule metal, Molecule complex, double constant, params (Molecule, int)[] held)
        {
            Metal = metal;
            Complex = complex;
            Constant = constant;
            Held = held;
        }

        /// <summary> See <see cref="MetalComplex.FindHeldIons"/> </summary>
        public static IEnumerable<Molecule> FindHeldIons(ICollection<Molecule> fluids)
        {
            return All.Where(complex => fluids.Contains(complex.Complex)).Select(complex => complex.Metal);
        }
    }
}
