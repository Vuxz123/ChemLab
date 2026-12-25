using System.Linq;
using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.core.game.hand;
using com.ethnicthv.chemlab.client.game.effect;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.game.device
{
    /// <summary>
    /// Presses the solids of a cloudy liquid to the bottom of its tube, so that only the liquid can be poured out.
    /// </summary>
    public class Centrifuge : MonoBehaviour, IControlPanel, IGauge
    {
        [SerializeField] private Door lid;
        [SerializeField] private Transform rotor;
        [Tooltip("In seconds")]
        [SerializeField] private float duration = 6;
        [Tooltip("In degrees per second")]
        [SerializeField] private float speed = 1800;

        private float _rest;
        private LoopSound _sound;

        public bool IsRunning => _rest > 0;

        public string GetReading()
        {
            if (IsRunning) return $"{Mathf.CeilToInt(_rest)} s left";
            return lid.IsOpen ? "the lid is open" : "ready";
        }

        public string GetOperation(int control)
        {
            if (IsRunning) return null;
            return lid.IsClosed ? "Start" : "Close the lid";
        }

        public void Operate(int control)
        {
            if (IsRunning) return;
            if (!lid.IsClosed)
            {
                if (lid.IsOpen) lid.Operate();
                return;
            }

            _rest = duration;
            if (_sound == null) _sound = LoopSound.Create(transform, EffectAssets.Instance.centrifuge);
            lid.IsLocked = true;
        }

        private void Update()
        {
            if (!IsRunning) return;
            _rest -= Time.deltaTime;
            //Note: it starts and stops slowly
            var part = Mathf.Min(1, 2 * (duration - _rest) / duration, 2 * _rest / duration);
            rotor.Rotate(0, Mathf.Max(0, part) * speed * Time.deltaTime, 0, Space.Self);
            _sound.Volume = 0.7f * Mathf.Max(0, part);
            _sound.Pitch = Mathf.Lerp(0.5f, 1.3f, part);
            if (IsRunning) return;

            LabSound.Play(EffectAssets.Instance.beep, transform.position, 0.7f);
            rotor.localRotation = Quaternion.identity;
            lid.IsLocked = false;
            var tubes = rotor.GetComponentsInChildren<ToolSlot>().Where(slot => !slot.IsFree)
                .SelectMany(slot => slot.Tool.GetComponentsInChildren<BottleBehaviour>());
            foreach (var tube in tubes) tube.Settle();
        }
    }
}
