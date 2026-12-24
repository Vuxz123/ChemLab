using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.game.effect;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.game.device
{
    /// <summary>
    /// A vessel in a stand with a tap at its lower end.
    /// </summary>
    public abstract class TapVessel : StandVessel, IOperable
    {
        private const float OpenTurn = 90;
        private const float TurnSpeed = 10;

        [SerializeField] private Transform knob;

        public bool IsOpen { get; private set; }

        public string GetOperation()
        {
            if (IsOpen) return "Close the tap";
            return CanFlow ? OpenOperation : null;
        }

        public void Operate()
        {
            if (IsOpen) Close();
            else Open();
        }

        protected virtual string OpenOperation => "Open the tap";

        /// <summary> As the player did it the last time </summary>
        protected abstract void Open();

        protected void OpenTap()
        {
            if (IsOpen) return;
            IsOpen = true;
            PlayClick();
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            PlayClick();
        }

        protected virtual void Update()
        {
            var turn = Quaternion.Euler(IsOpen ? 0 : OpenTurn, 0, 0);
            knob.localRotation = Quaternion.Slerp(turn, knob.localRotation, Mathf.Exp(-TurnSpeed * Time.deltaTime));
            if (IsOpen && !CanFlow) Close();
            if (IsOpen) Flow();
            else HideStream();
        }

        /// <summary> Called every frame while the tap is open </summary>
        protected abstract void Flow();

        private void PlayClick() => LabSound.Play(EffectAssets.Instance.click, knob.position, 0.4f);
    }
}
