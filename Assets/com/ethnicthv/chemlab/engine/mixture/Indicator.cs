using UnityEngine;

namespace com.ethnicthv.chemlab.engine.mixture
{
    /// <summary>
    /// A dye whose color depends on the pH. There is so little of it that it does not change the pH itself.
    /// </summary>
    public sealed class Indicator
    {
        public static readonly Indicator Phenolphthalein = new("Phenolphthalein", 9.3f,
            (new Color(1, 1, 1), 0), (new Color(0.93f, 0.10f, 0.55f), 100), 2);

        public static readonly Indicator MethylOrange = new("Methyl Orange", 3.7f,
            (new Color(0.90f, 0.12f, 0.10f), 700), (new Color(1, 0.76f, 0.12f), 700));

        public static readonly Indicator BromothymolBlue = new("Bromothymol Blue", 7.1f,
            (new Color(0.97f, 0.86f, 0.12f), 700), (new Color(0.10f, 0.32f, 0.88f), 700));

        public static readonly Indicator Litmus = new("Litmus", 6.8f,
            (new Color(0.88f, 0.16f, 0.22f), 100), (new Color(0.20f, 0.26f, 0.84f), 100));

        public static readonly Indicator[] All = { Phenolphthalein, MethylOrange, BromothymolBlue, Litmus };

        public string Name { get; }

        /// <summary> At this pH there is as much of the one form as of the other </summary>
        public float Middle { get; }

        // How many protons it loses when it changes, with more of them it changes faster
        private readonly int _protons;

        // How much a gram per liter colors
        private readonly (Color Color, float Strength) _acid;
        private readonly (Color Color, float Strength) _base;

        private Indicator(string name, float middle, (Color, float) acid, (Color, float) @base,
            int protons = 1)
        {
            _protons = protons;
            Name = name;
            Middle = middle;
            _acid = acid;
            _base = @base;
        }

        /// <param name="ph"> Of the liquid around it </param>
        /// <param name="strength"> How much a gram per liter colors, 0 if it has no color </param>
        public Color GetColor(float ph, out float strength)
        {
            var basePart = 1 / (1 + Mathf.Pow(10, _protons * (Middle - ph)));
            var acid = (1 - basePart) * _acid.Strength;
            var alkaline = basePart * _base.Strength;
            strength = acid + alkaline;
            return strength <= 0 ? Color.white : Mix(_acid.Color, _base.Color, alkaline / strength);
        }

        /// <summary> Each dye takes away a part of the light, so that yellow and blue become green </summary>
        internal static Color Mix(Color first, Color second, float part)
        {
            float MixPart(float a, float b) => Mathf.Pow(a, 1 - part) * Mathf.Pow(b, part);
            return new Color(MixPart(first.r, second.r), MixPart(first.g, second.g), MixPart(first.b, second.b));
        }
    }
}
