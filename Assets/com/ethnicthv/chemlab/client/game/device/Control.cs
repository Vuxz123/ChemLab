using com.ethnicthv.chemlab.client.api.core.game;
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

        private IControlPanel _panel;
        private IControlPanel Panel => _panel ??= GetComponentInParent<IControlPanel>();

        public string GetOperation() => Panel.GetOperation(number);
        public void Operate() => Panel.Operate(number);
    }
}
