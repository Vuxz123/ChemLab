using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.molecule;
using UnityEngine;

namespace com.ethnicthv.chemlab.engine.mixture
{
    // Dyes that show the pH, and what takes their color away
    public partial class Mixture
    {
        private const float MostDyeOpacity = 0.85F;

        // Which part of a dye fades in a second, with a mole of it in a liter. Published for a blue dye, Brilliant Blue R, as
        // there is nothing about litmus: https://ajol.info/index.php/sajc/article/view/122493. The one of chlorine is the size of
        // it for azo dyes in an acid, and the one of bromine is only estimated
        private static readonly (Molecule Molecule, float Rate)[] Bleaches =
        {
            (Molecules.Chlorine, 100), (Molecules.HypochlorousAcid, 22.2f), (Molecules.Hypochlorite, 1.2f), (Molecules.Bromine, 2)
        };

        // In grams per liter, nobody can see less
        private const float SmallestDye = 0.00001F;

        // In grams per liter. Most Mixtures have none.
        private Dictionary<Indicator, float> _indicators;

        public void AddIndicator(Indicator indicator, float gramsPerLiter)
        {
            _indicators ??= new Dictionary<Indicator, float>();
            _indicators[indicator] = GetIndicator(indicator) + gramsPerLiter;
            if (GetBleaching() > 0) _equilibrium = false;
        }

        /// <returns> In grams per liter </returns>
        public float GetIndicator(Indicator indicator)
        {
            return _indicators != null && _indicators.TryGetValue(indicator, out var grams) ? grams : 0;
        }

        /// <param name="factor"> How much more there is of it in a liter than in the other Mixture </param>
        private void AddIndicatorsOf(Mixture other, float factor)
        {
            if (other._indicators == null) return;
            foreach (var (indicator, grams) in other._indicators) AddIndicator(indicator, grams * factor);
        }

        private void ScaleIndicators(float factor)
        {
            if (_indicators == null) return;
            foreach (var indicator in _indicators.Keys.ToList()) _indicators[indicator] *= factor;
        }

        /// <summary>
        /// Let chlorine and bleach destroy the dyes. There is so little of them that it uses nearly nothing up.
        /// </summary>
        private void BleachIndicators(float seconds)
        {
            if (_indicators == null) return;
            var bleaching = GetBleaching();
            if (bleaching <= 0) return;

            ScaleIndicators(Mathf.Exp(-bleaching * seconds));
            foreach (var indicator in _indicators.Keys.ToList())
            {
                if (_indicators[indicator] < SmallestDye) _indicators.Remove(indicator);
            }

            if (_indicators.Count == 0) _indicators = null;
            else _equilibrium = false;
        }

        /// <returns> Which part of the dyes fades in a second, more than 1 if it takes less than that </returns>
        private float GetBleaching()
        {
            var sum = 0.0F;
            foreach (var (molecule, rate) in Bleaches) sum += rate * GetMoles(molecule);
            return sum;
        }

        private Color AddDyes(Color liquid)
        {
            if (_indicators == null || !TryGetPH(out var ph)) return liquid;

            var total = 0.0F;
            var dye = Color.white;
            foreach (var (indicator, grams) in _indicators)
            {
                var color = indicator.GetColor(ph, out var strength);
                strength *= grams;
                if (strength <= 0) continue;
                total += strength;
                dye = Indicator.Mix(dye, color, strength / total);
            }

            var opacity = 1.0F - Mathf.Exp(-total);
            dye.a = Mathf.Max(liquid.a, MostDyeOpacity);
            return Color.Lerp(liquid, dye, opacity);
        }
    }
}
