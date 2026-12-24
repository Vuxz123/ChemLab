using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.core.game.hand;
using com.ethnicthv.chemlab.client.game.effect;
using com.ethnicthv.chemlab.client.game.tool;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.game.device
{
    /// <summary>
    /// A vessel in a stand, whose liquid runs into what stands below.
    /// </summary>
    [RequireComponent(typeof(BottleBehaviour))]
    public abstract class StandVessel : MonoBehaviour, IUsePoint
    {
        // Mixing is slow, so it is not done every frame. In seconds.
        private const float Step = 0.05f;

        private const float StreamWidth = 0.025f;
        private const float StreamVolume = 0.2f;

        [SerializeField] protected Vessel vessel;
        [SerializeField] protected ToolSlot plate;
        [SerializeField] protected Transform tip;

        private BottleBehaviour _content;
        private LineRenderer _stream;
        private LoopSound _sound;
        private float _wait;

        protected BottleBehaviour Content => _content == null ? _content = GetComponent<BottleBehaviour>() : _content;

        protected IMixtureContainer Receiver => plate.IsFree ? null : plate.Tool.GetComponentInChildren<IMixtureContainer>();

        protected bool CanFlow => !Content.IsEmpty() && Receiver is { } receiver && !Pouring.IsFull(receiver);

        public Vector3 GetUsePoint(HandPose pose) => vessel.Mouth;

        /// <summary> Call it every frame while the liquid runs </summary>
        /// <param name="rate"> In liters per second </param>
        /// <param name="most"> In liters, not more than this now </param>
        /// <returns> What ran out </returns>
        protected float Run(float rate, float most = float.PositiveInfinity)
        {
            _wait += Time.deltaTime;
            if (_wait < Step) return 0;
            var volume = Mathf.Min(rate * Mathf.Min(_wait, 2 * Step), most);
            _wait = 0;
            var color = Content.GetPourableMixture().GetLiquidColor();
            var poured = Pouring.Pour(Content, Receiver, volume);
            if (poured <= 0)
            {
                HideStream();
                return 0;
            }

            if (_stream == null)
            {
                _stream = Stream.Create(transform, vessel.TubeMaterial);
                _sound = LoopSound.Create(tip, EffectAssets.Instance.pour);
            }

            color.a = Mathf.Max(color.a, 0.4f);
            Stream.Show(_stream, tip.position, FindSurface(), color, StreamWidth);
            _sound.Volume = StreamVolume;
            return poured;
        }

        protected Vector3 FindSurface()
        {
            var below = plate.IsFree ? null : plate.Tool.GetComponentInChildren<Vessel>();
            var height = below == null ? plate.transform.position.y : below.Depth.y;
            return new Vector3(tip.position.x, height, tip.position.z);
        }

        protected void HideStream()
        {
            if (_stream == null) return;
            _stream.enabled = false;
            _sound.Volume = 0;
        }
    }
}
