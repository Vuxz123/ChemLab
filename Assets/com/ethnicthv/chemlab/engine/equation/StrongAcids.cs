using System.Collections.Generic;
using com.ethnicthv.chemlab.engine.molecule;

namespace com.ethnicthv.chemlab.engine.equation
{
    /// <summary>
    /// The acids that lose all of their protons in water.
    /// </summary>
    internal static class StrongAcids
    {
        private static readonly Dictionary<Molecule, (Molecule Ion, int Protons)> Acids = new()
        {
            [Molecules.HydrochloricAcid] = (Molecules.Chloride, 1),
            [Molecules.HydrobromicAcid] = (Molecules.Bromide, 1),
            [Molecules.NitricAcid] = (Molecules.Nitrate, 1),
            [Molecules.SulfuricAcid] = (Molecules.Sulfate, 2),
            [Molecules.Hydrogensulfate] = (Molecules.Sulfate, 1)
        };

        /// <returns> The Molecule itself if it is not one of them </returns>
        public static (Molecule Ion, int Protons) Split(Molecule molecule)
        {
            return Acids.TryGetValue(molecule, out var parts) ? parts : (molecule, 0);
        }

        /// <returns> Whether the ion lets protons go, so that both are an acid in the bottle </returns>
        public static bool IsFromStrongAcid(Molecule ion)
        {
            return ion == Molecules.Chloride || ion == Molecules.Bromide || ion == Molecules.Iodide ||
                   ion == Molecules.Nitrate || ion == Molecules.Sulfate;
        }
    }
}
