using System.Linq;
using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.core.game.hand;
using TMPro;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.game.device
{
    /// <summary>
    /// Shows the mass of what stands on it. Set it to zero with an empty dish to weigh only the content.
    /// </summary>
    public class ElectronicScale : MonoBehaviour, IControlPanel
    {
        // In grams
        private const float Precision = 0.01f;

        // In seconds
        private const float Interval = 0.2f;

        [SerializeField] private ToolSlot platform;
        [SerializeField] private TextMeshPro display;

        private float _zero;
        private float _wait;

        public float Shown => Mathf.Round((Measure() - _zero) / Precision) * Precision;

        public string GetOperation(int control) => "Set to zero";

        public void Operate(int control)
        {
            _zero = Measure();
            _wait = 0;
        }

        private float Measure()
        {
            return platform.IsFree ? 0 : platform.Tool.GetComponentsInChildren<IHasMass>().Sum(item => item.GetMass());
        }

        private void Update()
        {
            _wait -= Time.deltaTime;
            if (_wait > 0) return;
            _wait = Interval;
            display.text = $"{Shown:0.00} g";
        }
    }
}
