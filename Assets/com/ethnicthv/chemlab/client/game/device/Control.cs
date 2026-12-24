using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.game.effect;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.game.device
{
    /// <summary>
    /// A machine with switches and knobs, that are told apart by their number.
    /// </summary>
    public interface IControlPanel
    {
        string GetOperation(int control);
        void Operate(int control);
    }

    /// <summary>
    /// One switch or knob of a machine.
    /// </summary>
    public class Control : MonoBehaviour, IOperable
    {
        [SerializeField] private int number;
        [Tooltip("What lights up when the player looks at it. All of it if this is empty")]
        [SerializeField] private Transform visiblePart;

        private IControlPanel _panel;
        private IControlPanel Panel => _panel ??= GetComponentInParent<IControlPanel>();

        public Transform VisiblePart => visiblePart != null ? visiblePart : transform;

        public string GetOperation() => Panel.GetOperation(number);

        public void Operate()
        {
            LabSound.Play(EffectAssets.Instance.click, transform.position, 0.6f);
            Panel.Operate(number);
        }
    }
}
