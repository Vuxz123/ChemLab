using System.Linq;
using com.ethnicthv.chemlab.client.core.game.hand;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.game.device
{
    /// <summary>
    /// Presses the solids of a cloudy liquid to the bottom of its tube, so that only the liquid can be poured out.
    /// </summary>
    public class Centrifuge : MonoBehaviour, IControlPanel
    {
        [SerializeField] private Door lid;
        [SerializeField] private Transform rotor;
        [Tooltip("In seconds")]
        [SerializeField] private float duration = 6;
        [Tooltip("In degrees per second")]
        [SerializeField] private float speed = 1800;

        private float _rest;

        public bool IsRunning => _rest > 0;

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
            lid.IsLocked = true;
        }

        private void Update()
        {
            if (!IsRunning) return;
            _rest -= Time.deltaTime;
            //Note: it starts and stops slowly
            var part = Mathf.Min(1, 2 * (duration - _rest) / duration, 2 * _rest / duration);
            rotor.Rotate(0, Mathf.Max(0, part) * speed * Time.deltaTime, 0, Space.Self);
            if (IsRunning) return;

            rotor.localRotation = Quaternion.identity;
            lid.IsLocked = false;
            var tubes = rotor.GetComponentsInChildren<ToolSlot>().Where(slot => !slot.IsFree)
                .SelectMany(slot => slot.Tool.GetComponentsInChildren<BottleBehaviour>());
            foreach (var tube in tubes) tube.Settle();
        }
    }
}
