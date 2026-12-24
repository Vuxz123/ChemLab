using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;

namespace com.ethnicthv.chemlab.client.ui.notebook
{
    /// <summary>
    /// A container for the preview, which has no laboratory.
    /// </summary>
    public class PreviewVessel : IMixtureContainer, IHasName
    {
        private readonly float _maxVolume;
        private string _name;
        private Mixture _mixture;
        private float _volume;

        /// <param name="volume"> Of water in it, in liters </param>
        public PreviewVessel(string name, float maxVolume, float volume)
        {
            _name = name;
            _maxVolume = maxVolume;
            if (volume > 0) SetMixtureAndVolume(Mixture.Pure(Molecules.Water), volume);
        }

        public string GetName() => _name;
        public void SetName(string newName) => _name = newName;
        public float GetMaxVolume() => _maxVolume;
        public float GetVolume() => _volume;
        public void SetVolume(float volume) => _volume = volume;
        public Mixture GetMixture() => _mixture;
        public void SetMixture(Mixture mixture) => _mixture = mixture;
        public void SetMixtureAndVolume(Mixture mixture, float volume) => (_mixture, _volume) = (mixture, volume);
        public (Mixture mixture, float volume) GetMixtureAndVolume() => (_mixture, _volume);
        public bool IsEmpty() => _mixture == null;
        public void Clear() => (_mixture, _volume) = (null, 0);
    }
}
