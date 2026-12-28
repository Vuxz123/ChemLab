using System.Linq;
using com.ethnicthv.chemlab.engine.api.element;

namespace com.ethnicthv.chemlab.engine.molecule
{
    /// <summary>
    /// The colors of the ions that are not registered, and of the salts that have none of their own. They are written as
    /// alpha, red, green and blue.
    /// </summary>
    internal static class IonColors
    {
        private const int White = unchecked((int)0xFFFFFFFF);
        private const int Black = unchecked((int)0xFF282828);
        private const int PaleYellow = unchecked((int)0xFFF0E070);
        private const int Cream = unchecked((int)0xFFF4EFC4);

        // How much of the color of the ion is in the salt, as a powder is paler
        private const float SaltStrength = 0.6f;

        /// <returns> null if the Molecule is not an ion with a color </returns>
        public static int? Find(Molecule ion)
        {
            if (ion.GetAtoms().Count != 1) return null;
            return (ion.GetAtoms()[0].GetElement(), ion.GetCharge()) switch
            {
                (Element.Cobalt, 2) => unchecked((int)0x80E06080),
                (Element.Manganese, 2) => 0x30F0C0D0,
                (Element.Chromium, 3) => unchecked((int)0x80407860),
                _ => null
            };
        }

        public static int FindForSalt(Molecule salt)
        {
            var ions = salt.Ions.Select(entry => entry.Ion).ToList();
            //Note: neither of the ions has a color, but the crystals do. Only how they look, not measured
            if (ions.Contains(Molecules.SilverIon) && ions.Contains(Molecules.Iodide)) return PaleYellow;
            if (ions.Contains(Molecules.SilverIon) && ions.Contains(Molecules.Carbonate)) return Cream;
            if (ions.Any(ion => IsSulfide(ion) || ion == Molecules.Oxide) && ions.Any(IsHeavyMetal)) return Black;

            var colored = ions.FirstOrDefault(ion => ion.GetCharge() > 0 && HasColor(ion));
            if (colored == null) return White;

            var color = colored.GetColor();
            return unchecked((int)0xFF000000) | Mix(color >> 16) << 16 | Mix(color >> 8) << 8 | Mix(color);

            static int Mix(int part) => (int)(255 + ((part & 255) - 255) * SaltStrength);
        }

        private static bool HasColor(Molecule ion)
        {
            return (ion.GetColor() & 0xFFFFFF) != 0xFFFFFF;
        }

        private static bool IsSulfide(Molecule ion)
        {
            return ion.GetAtoms().Count == 1 && ion.GetAtoms()[0].GetElement() == Element.Sulfur;
        }

        private static bool IsHeavyMetal(Molecule ion)
        {
            return ion.GetAtoms()[0].GetElement() is Element.Copper or Element.Silver or Element.Lead or Element.Iron
                or Element.Nickel or Element.Cobalt or Element.Mercury;
        }
    }
}
