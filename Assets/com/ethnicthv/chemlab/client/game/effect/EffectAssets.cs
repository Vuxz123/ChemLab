using UnityEngine;

namespace com.ethnicthv.chemlab.client.game.effect
{
    /// <summary>
    /// The sounds and materials of what happens in the laboratory. Replace a clip here to change it everywhere.
    /// </summary>
    public class EffectAssets : ScriptableObject
    {
        public const string Name = "LabEffects";

        [Header("Materials")]
        public Material cloud;
        public Material bubble;
        public Material highlightMask;
        public Material highlightOutline;

        [Header("Sounds that go on")]
        public AudioClip fizz;
        public AudioClip boil;
        public AudioClip flame;
        public AudioClip pour;
        public AudioClip tap;
        public AudioClip centrifuge;
        public AudioClip chalk;

        [Header("Short sounds")]
        public AudioClip pop;
        public AudioClip ignite;
        public AudioClip glass;
        public AudioClip thud;
        public AudioClip click;
        public AudioClip door;
        public AudioClip beep;
        public AudioClip grains;
        public AudioClip drop;
        public AudioClip step;
        public AudioClip chime;

        private static EffectAssets _instance;

        public static EffectAssets Instance =>
            _instance != null ? _instance : _instance = Resources.Load<EffectAssets>(Name);
    }
}
