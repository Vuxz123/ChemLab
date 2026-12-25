using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.game.room;
using com.ethnicthv.chemlab.engine.mixture;

namespace com.ethnicthv.chemlab.client.game
{
    /// <summary>
    /// A little liquid in a tool. Nothing reacts in it until it is let out.
    /// </summary>
    public class LiquidPortion : IMixtureContainer
    {
        private Mixture _mixture;
        private float _volume;

        /// <summary> In liters </summary>
        public float MaxVolume { get; set; }

        public SecretContents Secrets { get; } = new();

        public LiquidPortion(float maxVolume)
        {
            MaxVolume = maxVolume;
        }

        public float GetMaxVolume() => MaxVolume;
        public float GetVolume() => _volume;
        public void SetVolume(float volume) => _volume = volume;
        public Mixture GetMixture() => _mixture;
        public void SetMixture(Mixture mixture) => _mixture = mixture;
        public void SetMixtureAndVolume(Mixture mixture, float volume) => (_mixture, _volume) = (mixture, volume);
        public (Mixture mixture, float volume) GetMixtureAndVolume() => (_mixture, _volume);
        public bool IsEmpty() => _mixture == null || _volume <= 0;

        public void Clear()
        {
            SetMixtureAndVolume(null, 0);
            Secrets.Clear();
        }
    }
}
