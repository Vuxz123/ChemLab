using System.Collections.Generic;
using com.ethnicthv.chemlab.engine.api.mixture;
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
        public void Collect(Phases phases)
        {
            if (Mixture == null)
            {
                Mixture = phases.GasMixture;
                return;
            }

            var mixtures = new Dictionary<Mixture, float> { { Mixture, 1f } };
            if (phases.GasVolume > 0)
            {
                mixtures.Add(phases.GasMixture, 1f);
            }

            Mix(mixtures);
            Volume = phases.GasVolume;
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

        private void Mix(Dictionary<Mixture, float> mixtures)
        {
            var (mixture, volume) = Mixture.Mix(mixtures);
            mixture.Scale(1 / volume);
            Mixture = mixture;
        }
    }
}
