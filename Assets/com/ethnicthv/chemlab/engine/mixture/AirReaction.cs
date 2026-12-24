using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.molecule;
using com.ethnicthv.chemlab.engine.reaction;

namespace com.ethnicthv.chemlab.engine.mixture
{
    /// <summary>
    /// What the oxygen that water takes from the air does. It goes only one way, and it never changes once created.
    /// </summary>
    internal sealed class AirReaction
    {
        // For a mole of both in a liter and a second at 25 degrees, unless something else is said.
        // Iron(II) needs hydroxide twice. Published as 2.7E13 for a minute and an atmosphere of oxygen:
        // https://repository.kulib.kyoto-u.ac.jp/server/api/core/bitstreams/03674901-1f84-486d-a5e1-81aa8c677d3d/content
        private const double IronRate = 2.7E13 / 60 / OxygenForAtmosphere;

        // Published for a pH of 9.8, as 33 for an hour: https://escholarship.org/content/qt28x886fv/qt28x886fv.pdf
        private const double SulfideRate = 33 / 3600.0;

        // Estimated: the solid hydroxide becomes brown wherever oxygen gets to it
        private const double IronHydroxideRate = 1;

        // Estimated, it depends a lot on traces of metals
        private const double SulfiteRate = 0.5;

        // For a cm². Estimated: rust goes about 0.1 mm deep in a year
        private const double RustRate = 1.7E-7;

        // In moles for a liter. An acid dissolves iron without the air, and a base protects it
        private const double MostRustAcid = 1E-4;
        private const double MostRustBase = 1E-4;

        // In moles for a liter, with the usual value of its solubility
        private const double OxygenForAtmosphere = 1.3E-3;
        private const double OxygenInAir = 0.21;
        private const double OxygenHeat = -12;

        private static readonly Molecule Iron2Hydroxide = SaltCatalog.Get(Molecules.Iron2Ion, Molecules.Hydroxide);

        private static readonly AirReaction[] All =
        {
            new(new[] { (Molecules.Iron2Ion, 4), (Molecules.Water, 10) }, 1, new[] { (Molecules.IronTrihydroxide, 4), (Molecules.Proton, 8) },
                mixture => IronRate * mixture.GetMoles(Molecules.Iron2Ion) * Math.Pow(mixture.GetMoles(Molecules.Hydroxide), 2)),
            new(new[] { (Iron2Hydroxide, 4), (Molecules.Water, 2) }, 1, new[] { (Molecules.IronTrihydroxide, 4) }, _ => IronHydroxideRate),
            new(new[] { (Molecules.Iron, 4), (Molecules.Water, 6) }, 3, new[] { (Molecules.IronTrihydroxide, 4) },
                mixture => mixture.GetMoles(Molecules.Proton) > MostRustAcid || mixture.GetMoles(Molecules.Hydroxide) > MostRustBase
                    ? 0 : RustRate * mixture.GetSurface(Molecules.Iron)),
            new(new[] { (Molecules.Hydrogensulfide, 2) }, 1, new[] { (Molecules.Sulfur, 2), (Molecules.Hydroxide, 2) },
                mixture => SulfideRate * mixture.GetMoles(Molecules.Hydrogensulfide)),
            new(new[] { (Molecules.Sulfite, 2) }, 1, new[] { (Molecules.Sulfate, 2) },
                mixture => SulfiteRate * mixture.GetMoles(Molecules.Sulfite))
        };

        /// <summary> Without the oxygen </summary>
        public readonly (Molecule Molecule, int Count)[] Reactants;

        public readonly int Oxygen;
        public readonly (Molecule Molecule, int Count)[] Products;

        /// <summary> In kJ for a mole of the reaction </summary>
        public readonly double Enthalpy;

        // How fast the first reactant goes away, for a mole of oxygen in a liter
        private readonly Func<Mixture, double> _getRate;

        private AirReaction((Molecule Molecule, int Count)[] reactants, int oxygen, (Molecule, int)[] products, Func<Mixture, double> getRate)
        {
            Reactants = reactants;
            Oxygen = oxygen;
            Products = products;
            _getRate = getRate;
            //Note: all of these have a known energy
            Enthalpy = ReactionEnergy.Find(reactants.Append((Molecules.Oxygen, oxygen)), products).Value.Enthalpy;
        }

        public static List<AirReaction> FindAll(ICollection<Molecule> fluids, ICollection<Molecule> solids)
        {
            return All.Where(reaction => fluids.Contains(reaction.Reactants[0].Molecule) || solids.Contains(reaction.Reactants[0].Molecule)).ToList();
        }

        /// <param name="oxygen"> In the water, in moles for a liter </param>
        /// <returns> How many moles of the reaction a liter does in a second </returns>
        public double GetSpeed(Mixture mixture, double oxygen)
        {
            return _getRate(mixture) * oxygen / Reactants[0].Count;
        }

        /// <returns> In moles for a liter, as much as water takes from the air </returns>
        public static double GetMostOxygen(double temperature)
        {
            return ReactionEnergy.ChangeConstant(OxygenForAtmosphere * OxygenInAir, OxygenHeat, temperature);
        }
    }
}
