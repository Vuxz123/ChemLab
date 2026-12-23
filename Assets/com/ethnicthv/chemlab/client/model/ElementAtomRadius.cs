using System.Collections.Generic;
using com.ethnicthv.chemlab.engine.api.atom;
using com.ethnicthv.chemlab.engine;
using com.ethnicthv.chemlab.engine.api.element;

namespace com.ethnicthv.chemlab.client.model
{
    public static class ElementAtomRadius
    {
        private static Dictionary<Element, float> _rawRadius = new()
        {
            {Element.Hydrogen, 0.21f},
            {Element.Helium, 0.31f},
            {Element.Lithium, 0.76f},
            {Element.Beryllium, 0.59f},
            {Element.Boron, 0.50f},
            {Element.Carbon, 0.41f},
            {Element.Nitrogen, 0.36f},
            {Element.Oxygen, 0.32f},
            {Element.Fluorine, 0.29f},
            {Element.Neon, 0.26f},
            {Element.Sodium, 1.02f},
            {Element.Magnesium, 0.86f},
            {Element.Aluminum, 0.75f},
            {Element.Silicon, 0.70f},
            {Element.Phosphorus, 0.66f},
            {Element.Sulfur, 0.62f},
            {Element.Chlorine, 0.58f},
            {Element.Argon, 0.57f},
            {Element.Potassium, 1.38f},
            {Element.Calcium, 1.00f},
            {Element.Scandium, 0.75f},
            {Element.Titanium, 0.70f},
            {Element.Vanadium, 0.65f},
            {Element.Chromium, 0.60f},
            {Element.Manganese, 0.53f},
            {Element.Iron, 0.56f},
            {Element.Cobalt, 0.52f},
            {Element.Nickel, 0.49f},
            {Element.Copper, 0.53f},
            {Element.Zinc, 0.54f},
            {Element.Gallium, 0.62f},
            {Element.Germanium, 0.73f},
            {Element.Arsenic, 1.18f},
            {Element.Selenium, 1.20f},
            {Element.Bromine, 0.94f},
            {Element.Krypton, 0.88f},
            {Element.Rubidium, 2.03f},
            {Element.Strontium, 1.12f},
            {Element.Yttrium, 0.90f},
            {Element.Zirconium, 0.75f},
            {Element.Niobium, 0.69f},
            {Element.Molybdenum, 0.65f},
            {Element.Technetium, 0.60f},
            {Element.Ruthenium, 0.57f},
            {Element.Rhodium, 0.55f},
            {Element.Palladium, 0.53f},
            {Element.Silver, 1.72f},
            {Element.Cadmium, 1.58f},
            {Element.Indium, 1.44f},
            {Element.Tin, 1.41f},
            {Element.Antimony, 1.38f},
            {Element.Tellurium, 1.35f},
            {Element.Iodine, 1.33f},
            {Element.Xenon, 1.31f},
            {Element.Cesium, 2.35f},
            {Element.Barium, 1.96f},
            {Element.Lanthanum, 1.69f},
            {Element.Cerium, 1.65f},
            {Element.Praseodymium, 1.65f},
            {Element.Neodymium, 1.64f},
            {Element.Promethium, 1.63f},
            {Element.Samarium, 1.62f},
            {Element.Europium, 1.85f},
            {Element.Gadolinium, 1.61f},
            {Element.Terbium, 1.59f},
            {Element.Dysprosium, 1.59f},
            {Element.Holmium, 1.58f},
            {Element.Erbium, 1.57f},
            {Element.Thulium, 1.56f},
            {Element.Ytterbium, 1.55f},
            {Element.Lutetium, 1.54f},
            {Element.Hafnium, 1.53f},
            {Element.Tantalum, 1.48f},
            {Element.Tungsten, 1.41f},
            {Element.Rhenium, 1.37f},
            {Element.Osmium, 1.34f},
            {Element.Iridium, 1.32f},
            {Element.Platinum, 1.30f},
            {Element.Gold, 1.44f},
            {Element.Mercury, 1.49f},
            {Element.Thallium, 1.48f},
            {Element.Lead, 1.47f},
            {Element.Bismuth, 1.46f},
            {Element.Polonium, 1.46f},
            {Element.Astatine, 1.45f},
            {Element.Radon, 1.45f},
            {Element.Francium, 2.75f},
            {Element.Radium, 2.31f},
            {Element.Actinium, 2.00f},
            {Element.Thorium, 1.79f},
            {Element.Protactinium, 1.63f},
            {Element.Uranium, 1.54f},
            {Element.Neptunium, 1.48f},
            {Element.Plutonium, 1.42f},
            {Element.Americium, 1.36f},
            {Element.Curium, 1.30f},
            {Element.Berkelium, 1.53f},
            {Element.Californium, 1.83f},
            {Element.Einsteinium, 1.80f},
            {Element.Fermium, 1.80f},
            {Element.Mendelevium, 1.80f},
            {Element.Nobelium, 1.80f},
            {Element.Lawrencium, 1.80f},
            {Element.Rutherfordium, 1.80f},
            {Element.Dubnium, 1.80f},
            {Element.Seaborgium, 1.80f},
            {Element.Bohrium, 1.80f},
            {Element.Hassium, 1.80f},
            {Element.Meitnerium, 1.80f},
            {Element.Darmstadtium, 1.80f},
            {Element.Roentgenium, 1.80f},
            {Element.Copernicium, 1.80f},
            {Element.Nihonium, 1.80f},
            {Element.Flerovium, 1.80f},
            {Element.Moscovium, 1.80f},
            {Element.Livermorium, 1.80f},
            {Element.Tennessine, 1.80f},
            {Element.Oganesson, 1.80f}
        };
        
        public static IReadOnlyDictionary<Element, float> Radius => _rawRadius;

        // How large an ion of 1 angstrom is drawn
        private const float IonScale = 0.6f;

        // In angstroms, of the ions that are a single atom
        private static readonly Dictionary<(Element, int), float> IonRadius = new()
        {
            {(Element.Lithium, 1), 0.76f}, {(Element.Sodium, 1), 1.02f}, {(Element.Potassium, 1), 1.38f},
            {(Element.Rubidium, 1), 1.52f}, {(Element.Cesium, 1), 1.67f}, {(Element.Silver, 1), 1.15f},
            {(Element.Magnesium, 2), 0.72f}, {(Element.Calcium, 2), 1.00f}, {(Element.Strontium, 2), 1.18f},
            {(Element.Barium, 2), 1.35f}, {(Element.Manganese, 2), 0.83f}, {(Element.Iron, 2), 0.78f},
            {(Element.Cobalt, 2), 0.75f}, {(Element.Nickel, 2), 0.69f}, {(Element.Copper, 2), 0.73f},
            {(Element.Zinc, 2), 0.74f}, {(Element.Cadmium, 2), 0.95f}, {(Element.Tin, 2), 1.18f},
            {(Element.Lead, 2), 1.19f}, {(Element.Mercury, 2), 1.02f}, {(Element.Aluminum, 3), 0.54f},
            {(Element.Chromium, 3), 0.62f}, {(Element.Iron, 3), 0.65f}, {(Element.Fluorine, -1), 1.33f},
            {(Element.Chlorine, -1), 1.81f}, {(Element.Bromine, -1), 1.96f}, {(Element.Iodine, -1), 2.20f},
            {(Element.Oxygen, -2), 1.40f}, {(Element.Sulfur, -2), 1.84f}
        };

        /// <returns> The size that the atom is drawn with, null if it is not known </returns>
        public static float? Find(Atom atom)
        {
            if (IonRadius.TryGetValue((atom.GetElement(), (int)atom.FormalCharge), out var ion)) return ion * IonScale;
            return Radius.TryGetValue(atom.GetElement(), out var radius) ? radius : null;
        }

        public static float GetBondLength(Atom first, Atom second)
        {
            return Radius[first.GetElement()] + Radius[second.GetElement()] + 1;
        }
    }
}