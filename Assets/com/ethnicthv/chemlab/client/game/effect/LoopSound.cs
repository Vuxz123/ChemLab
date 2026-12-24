using UnityEngine;

namespace com.ethnicthv.chemlab.client.game.effect
{
    /// <summary>
    /// A sound that goes on for as long as something happens. It gets louder and softer without a jump.
    /// </summary>
    public class LoopSound : MonoBehaviour
    {
        // Per second
        private const float Change = 4;

        private AudioSource _source;

        /// <summary> How loud it becomes, from 0 to 1 </summary>
        public float Volume { get; set; }

        public float Pitch
        {
            set => _source.pitch = value;
        }

        public bool IsPlaying => _source.isPlaying;

        public static LoopSound Create(Transform parent, AudioClip clip)
        {
            var sound = new GameObject($"Sound ({clip.name})").AddComponent<LoopSound>();
            sound.transform.SetParent(parent, false);
            sound._source = LabSound.Create(sound.gameObject, clip);
            sound._source.loop = true;
            sound._source.volume = 0;
            return sound;
        }

        private void Update()
        {
            _source.volume = Mathf.MoveTowards(_source.volume, Mathf.Clamp01(Volume), Change * Time.deltaTime);
            if (_source.volume <= 0)
            {
                _source.Stop();
                return;
            }

            if (_source.isPlaying) return;
            //Note: two bottles next to each other should not sound the same
            _source.time = Random.Range(0, 0.9f * _source.clip.length);
            _source.Play();
        }
    }
}
