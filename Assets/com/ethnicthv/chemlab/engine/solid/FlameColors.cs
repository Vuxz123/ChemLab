using System.Collections.Generic;
using com.ethnicthv.chemlab.engine.molecule;
using UnityEngine;

namespace com.ethnicthv.chemlab.engine.solid
{
    /// <summary>
    /// The color that the ions of a metal give to the flame of a gas burner.
    /// </summary>
    public static class FlameColors
    {
        // The weight says which one is seen when there are more: a little sodium hides all the others
        private static readonly Dictionary<Molecule, (Color Color, float Weight)> Colors = new()
        {
            { Molecules.LithiumIon, (new Color(1, 0.05f, 0.12f), 3) },
            { Molecules.SodiumIon, (new Color(1, 0.75f, 0), 20) },
            { Molecules.PotassiumIon, (new Color(0.72f, 0.42f, 1), 1) },
            { Molecules.CalciumIon, (new Color(1, 0.3f, 0.05f), 2) },
            { Molecules.StrontiumIon, (new Color(1, 0, 0.02f), 3) },
            { Molecules.BariumIon, (new Color(0.55f, 1, 0.2f), 2) },
            { Molecules.Copper2Ion, (new Color(0.05f, 1, 0.6f), 3) }
        };

        /// <param name="content"> Molecules with their moles, the salts count with their ions </param>
        /// <returns> null if nothing in it colors the flame </returns>
        public static Color? Find(IEnumerable<KeyValuePair<Molecule, float>> content)
        {
            var (sum, total) = (Color.clear, 0f);
            foreach (var (molecule, moles) in content)
            {
                if (!molecule.IsSalt)
                {
                    Add(molecule, moles);
                    continue;
                }

                foreach (var (ion, count) in molecule.Ions) Add(ion, count * moles);
            }

            if (total <= 0) return null;
            var color = sum / total;
            color.a = 1;
            return color;

            void Add(Molecule ion, float moles)
            {
                if (moles <= 0 || !Colors.TryGetValue(ion, out var known)) return;
                sum += known.Color * (known.Weight * moles);
                total += known.Weight * moles;
            }
        }
    }
}
