using System.Collections.Generic;
using com.ethnicthv.chemlab.client.game.room;
using com.ethnicthv.chemlab.engine.mixture;

namespace com.ethnicthv.chemlab.client.api.core.game
{
    public interface IMixtureContainer
    {
        public float GetMaxVolume();
        public float GetVolume();
        public void SetVolume(float volume);
        public Mixture GetMixture();
        public void SetMixture(Mixture mixture);
        public void SetMixtureAndVolume(Mixture mixture, float volume);
        public (Mixture mixture, float volume) GetMixtureAndVolume();
        public bool IsEmpty();
        public void Clear();

        public void AddMixture(Mixture mixture, float volume)
        {
            if (IsEmpty())
            {
                SetMixtureAndVolume(mixture.Copy(), volume);
                return;
            }

            var (newMixture, newVolume) = Mixture.Mix(new Dictionary<Mixture, float>
            {
                { GetMixture(), GetVolume() },
                { mixture, volume }
            });
            
            SetMixtureAndVolume(newMixture, newVolume);
        }

        /// <summary>
        /// What in it the player still has to find out. Null if the container does not remember it.
        /// </summary>
        public SecretContents Secrets => null;

        /// <summary>
        /// What comes out when it is tilted.
        /// </summary>
        public Mixture GetPourableMixture() => GetMixture();

        public float GetPourableVolume() => GetVolume();

        /// <summary>
        /// Some of it was poured out.
        /// </summary>
        public void TakeVolume(float amount)
        {
            var remaining = GetVolume() - amount;
            if (remaining > 0) SetVolume(remaining);
            else Clear();
        }

        /// <summary>
        /// Pour an amount of this container's content into the target, keeping what the target already holds.
        /// Nothing changes if there is not enough content, or not enough room in the target.
        /// </summary>
        public bool TryPourInto(IMixtureContainer target, float amount)
        {
            if (target == this || IsEmpty() || amount <= 0 || amount > GetPourableVolume()) return false;
            if (target.GetVolume() + amount > target.GetMaxVolume()) return false;

            target.AddMixture(GetPourableMixture(), amount);
            if (Secrets != null) target.Secrets?.Add(Secrets);
            TakeVolume(amount);
            return true;
        }
    }
}