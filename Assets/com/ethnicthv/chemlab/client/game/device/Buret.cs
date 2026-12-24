using System;
using System.Collections.Generic;
using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.core.game.hand;
using com.ethnicthv.chemlab.client.game.effect;
using com.ethnicthv.chemlab.client.game.tool;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.game.device
{
    /// <summary>
    /// A tube with a scale and a tap, in a stand. Its liquid falls into what stands below, drop by drop or in a stream.
    /// The scale starts at the top, so it shows how much was let out.
    /// </summary>
    [RequireComponent(typeof(BottleBehaviour))]
    public class Buret : MonoBehaviour, IOperable, IUsePoint, IGauge, IInteractablePlugin
    {
        private const float DropInterval = 0.35f;

        // In liters per second
        private const float StreamRate = 0.002f;

        // Mixing is slow, so it is not done every frame. In seconds.
        private const float Step = 0.05f;

        private const float StreamWidth = 0.025f;
        private const float StreamVolume = 0.2f;
        private const float OpenTurn = 90;
        private const float TurnSpeed = 10;

        [SerializeField] private Vessel vessel;
        [SerializeField] private ToolSlot plate;
        [SerializeField] private Transform tip;
        [SerializeField] private Transform knob;

        private IMixtureContainer _content;
        private DropDisplay _drop;
        private LineRenderer _stream;
        private LoopSound _sound;
        private bool _isStream;
        private float _wait;

        public bool IsOpen { get; private set; }

        private IMixtureContainer Content => _content ??= GetComponent<IMixtureContainer>();
        private IMixtureContainer Receiver => plate.IsFree ? null : plate.Tool.GetComponentInChildren<IMixtureContainer>();
        private bool CanFlow => !Content.IsEmpty() && Receiver is { } receiver && !Pouring.IsFull(receiver);

        public string GetOperation()
        {
            if (IsOpen) return "Close the tap";
            return CanFlow ? _isStream ? "Open the tap" : "Open the tap a little" : null;
        }

        public void Operate()
        {
            if (IsOpen) Close();
            else Open(_isStream);
        }

        /// <param name="isStream"> Whether it runs, or falls in drops </param>
        public void Open(bool isStream)
        {
            if (!CanFlow) return;
            _isStream = isStream;
            IsOpen = true;
            _wait = DropInterval;
            PlayClick();
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            PlayClick();
        }

        public void LetOneDropFall()
        {
            Close();
            if (CanFlow) LetDropFall();
        }

        public void OnGetOptions(ref List<(string name, Action onClick)> options)
        {
            if (!CanFlow) return;
            options.Add(("One drop", LetOneDropFall));
            options.Add(("Drop by drop", () => Open(false)));
            options.Add(("Let it run", () => Open(true)));
        }

        public Vector3 GetUsePoint(HandPose pose) => vessel.Mouth;

        public string GetReading()
        {
            if (Content.IsEmpty()) return "the buret is empty";
            var reading = $"{1000 * (Content.GetMaxVolume() - Content.GetVolume()):0.00} mL on the scale";
            return Receiver == null ? reading + ", nothing below" : reading;
        }

        private void Update()
        {
            _drop?.Update();
            var turn = Quaternion.Euler(IsOpen ? 0 : OpenTurn, 0, 0);
            knob.localRotation = Quaternion.Slerp(turn, knob.localRotation, Mathf.Exp(-TurnSpeed * Time.deltaTime));
            if (IsOpen && !CanFlow) Close();
            if (!IsOpen || !_isStream) HideStream();
            if (!IsOpen) return;

            _wait += Time.deltaTime;
            if (_isStream) Run();
            else if (_wait >= DropInterval) LetDropFall();
        }

        private void LetDropFall()
        {
            _wait = 0;
            var color = Content.GetPourableMixture().GetLiquidColor();
            if (Pouring.Pour(Content, Receiver, Pipet.Drop) <= 0) return;
            _drop ??= new DropDisplay(transform, vessel.TubeMaterial);
            _drop.Fall(tip.position, FindSurface(), color);
        }

        private void Run()
        {
            if (_wait < Step) return;
            var color = Content.GetPourableMixture().GetLiquidColor();
            Pouring.Pour(Content, Receiver, StreamRate * Mathf.Min(_wait, 2 * Step));
            _wait = 0;
            if (_stream == null)
            {
                _stream = Stream.Create(transform, vessel.TubeMaterial);
                _sound = LoopSound.Create(tip, EffectAssets.Instance.pour);
            }

            color.a = Mathf.Max(color.a, 0.4f);
            Stream.Show(_stream, tip.position, FindSurface(), color, StreamWidth);
            _sound.Volume = StreamVolume;
        }

        private Vector3 FindSurface()
        {
            var below = plate.Tool.GetComponentInChildren<Vessel>();
            var height = below == null ? plate.transform.position.y : below.Depth.y;
            return new Vector3(tip.position.x, height, tip.position.z);
        }

        private void HideStream()
        {
            if (_stream == null) return;
            _stream.enabled = false;
            _sound.Volume = 0;
        }

        private void PlayClick() => LabSound.Play(EffectAssets.Instance.click, knob.position, 0.4f);
    }
}
