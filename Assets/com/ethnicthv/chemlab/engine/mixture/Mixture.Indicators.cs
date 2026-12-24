using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace com.ethnicthv.chemlab.engine.mixture
{
    // Dyes that show the pH
    public partial class Mixture
    {
        private const float MostDyeOpacity = 0.85F;

        // In grams per liter. Most Mixtures have none.
        private Dictionary<Indicator, float> _indicators;

        public void AddIndicator(Indicator indicator, float gramsPerLiter)
        {
            _indicators ??= new Dictionary<Indicator, float>();
            _indicators[indicator] = GetIndicator(indicator) + gramsPerLiter;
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
