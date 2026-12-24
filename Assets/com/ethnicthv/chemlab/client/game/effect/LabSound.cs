using UnityEngine;

namespace com.ethnicthv.chemlab.client.game.effect
{
    /// <summary>
    /// Plays short sounds at a place in the laboratory.
    /// </summary>
    public static class LabSound
    {
        // Fifteen units are one meter
        private const float NearDistance = 12;
        private const float FarDistance = 150;

        private const float PitchChange = 0.06f;

        public static void Play(AudioClip clip, Vector3 position, float volume = 1)
        {
            //Note: machines are also operated in tests, without a scene
            if (!Application.isPlaying) return;

            var source = Create(new GameObject("Sound"), clip);
            source.transform.position = position;
            source.volume = volume;
            source.pitch = Random.Range(1 - PitchChange, 1 + PitchChange);
            source.Play();
            Object.Destroy(source.gameObject, clip.length / source.pitch + 0.1f);
        }

        internal static AudioSource Create(GameObject owner, AudioClip clip)
        {
            var source = owner.AddComponent<AudioSource>();
            source.clip = clip;
            source.playOnAwake = false;
            source.spatialBlend = 1;
            source.dopplerLevel = 0;
            source.minDistance = NearDistance;
            source.maxDistance = FarDistance;
            return source;
        }
    }
}
