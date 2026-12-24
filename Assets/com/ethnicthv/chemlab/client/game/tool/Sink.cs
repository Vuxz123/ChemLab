using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.game.device;
using com.ethnicthv.chemlab.client.game.effect;
using com.ethnicthv.chemlab.client.game.room;
using com.ethnicthv.chemlab.engine.molecule;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.game.tool
{
    /// <summary>
    /// Gives water while the tap is open, and takes everything that is poured into it.
    /// </summary>
    public class Sink : MonoBehaviour, IControlPanel, IUsePoint
    {
        // In liters per second
        public const float Flow = 0.25f;

        private const float StreamWidth = 0.2f;
        private const float PourHeight = 2.5f;
        private static readonly Color WaterColor = new(0.75f, 0.88f, 1, 0.55f);

        [SerializeField] private Transform spout;
        [SerializeField] private Transform drain;
        [SerializeField] private Transform knob;
        [SerializeField] private Material waterMaterial;

        private LineRenderer _stream;
        private LoopSound _sound;
        private SubstanceSupply _water;

        public bool IsOpen { get; private set; }
        public Vector3 Drain => drain.position;
        public IMixtureContainer Water => _water ??= new SubstanceSupply(new Substance("Water", Molecules.Water));

        public Vector3 GetUsePoint(HandPose pose)
        {
            return pose == HandPose.Over ? drain.position : drain.position + Vector3.up * PourHeight;
        }

        public string GetOperation(int control) => IsOpen ? "Close the tap" : "Open the tap";

        public void Operate(int control)
        {
            IsOpen = !IsOpen;
            knob.localRotation = Quaternion.Euler(IsOpen ? 90 : 0, 0, 0);
            if (_stream == null)
            {
                _stream = Stream.Create(transform, waterMaterial);
                _sound = LoopSound.Create(drain, EffectAssets.Instance.tap);
            }

            _sound.Volume = IsOpen ? 0.6f : 0;
            Stream.Show(_stream, spout.position, drain.position, WaterColor, StreamWidth);
            _stream.enabled = IsOpen;
        }
    }
}
