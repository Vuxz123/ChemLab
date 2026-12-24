using com.ethnicthv.chemlab.engine.mixture;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.game
{
    /// <summary>
    /// Oil and water in a vessel: milky just after they were mixed, then two layers.
    /// </summary>
    public class LayerSeparation
    {
        // Until there are two clear layers, in seconds
        private const float Duration = 5;
        private const float StirDuration = 0.5f;

        // Finding the layers is not cheap, and they change slowly
        private const int TicksBetweenSearches = 5;

        private const float Milkiness = 0.75f;
        private static readonly Color Milk = new(0.96f, 0.96f, 0.93f, 0.9f);

        private Mixture _mixture;
        private float _volume;
        private LiquidLayers _layers;
        private int _wait;
        private float _part;

        public bool HasLayers => _layers != null;

        /// <summary> Before that, both flow out together </summary>
        public bool IsSeparated => _part >= 1;

        /// <summary> Which part of the liquid is the lower layer </summary>
        public float LowerPart => _layers.LowerVolume / (_layers.LowerVolume + _layers.UpperVolume);

        public Color UpperColor { get; private set; }
        public Color LowerColor { get; private set; }

        /// <returns> null if there is one liquid only </returns>
        public LiquidLayers Find(Mixture mixture, float volume)
        {
            if (mixture == _mixture && Mathf.Approximately(volume, _volume)) return _layers;
            return Search(mixture, volume);
        }

        private LiquidLayers Search(Mixture mixture, float volume)
        {
            (_mixture, _volume, _wait) = (mixture, volume, TicksBetweenSearches);
            _layers = mixture == null || volume <= 0 ? null : mixture.FindLayers(volume);
            return _layers;
        }

        public void Update(Mixture mixture, float volume, float seconds, bool isStirred)
        {
            if (--_wait <= 0 || mixture != _mixture) Search(mixture, volume);
            if (_layers == null)
            {
                _part = 0;
                return;
            }

            _part = Mathf.Clamp01(_part + (isStirred ? -seconds / StirDuration : seconds / Duration));
            UpperColor = MixWithMilk(_layers.Upper.GetLiquidColor());
            //Note: the solids on the bottom are shown on their own
            LowerColor = MixWithMilk(_layers.Lower.GetLiquidColor(0));
        }

        private Color MixWithMilk(Color color)
        {
            return Color.Lerp(color, Milk, Milkiness * (1 - _part));
        }

        public void Stir()
        {
            _part = 0;
            _mixture = null;
        }
    }
}
