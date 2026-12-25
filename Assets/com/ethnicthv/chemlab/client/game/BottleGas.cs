using System.Collections.Generic;
using com.ethnicthv.chemlab.engine.mixture;

namespace com.ethnicthv.chemlab.client.game
{
    /// <summary>
    /// The gas above the liquid of a bottle, which escapes a little on every tick.
    /// </summary>
    public class BottleGas
    {
        private const float EscapedVolumePerTick = 0.025f;

        public Mixture Mixture { get; set; }
        public float Volume { get; private set; }

        public bool HasGas => Mixture != null && Volume > 0;

        /// <summary>
        /// Take the gas that the contents of the bottle released in this tick.
        /// </summary>
        public void Collect(Mixture released, float volume)
        {
            if (Mixture == null)
            {
                Mixture = released ?? Mixture.CreateMixture();
                return;
            }

            if (released != null)
            {
                Mix(new Dictionary<Mixture, float> { { Mixture, 1f }, { released, 1f } });
            }

            Volume = volume;
        }

        public void Add(Mixture mixture, float volume)
        {
            if (Mixture == null)
            {
                Mixture = mixture;
                Volume = volume;
                return;
            }

            Mix(new Dictionary<Mixture, float>
            {
                { Mixture, Volume },
                { mixture, volume }
            });
            Volume = 1;
        }

        public void Escape()
        {
            Volume -= EscapedVolumePerTick;
            if (Volume <= 0)
            {
                Mixture = null;
            }
        }

        public void Clear()
        {
            Mixture = null;
            Volume = 0;
        }

        private void Mix(Dictionary<Mixture, float> mixtures)
        {
            var (mixture, volume) = Mixture.Mix(mixtures);
            mixture.Scale(1 / volume);
            Mixture = mixture;
        }
    }
}
