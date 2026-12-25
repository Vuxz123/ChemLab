using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.core.game;
using com.ethnicthv.chemlab.client.core.game.hand;
using com.ethnicthv.chemlab.client.game.effect;
using com.ethnicthv.chemlab.client.game.room;
using com.ethnicthv.chemlab.client.game.tool;
using com.ethnicthv.chemlab.engine.mixture;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.game.device
{
    /// <summary>
    /// A cooled tube in a stand. The vapor that is led into it becomes a liquid and drips into what stands below.
    /// </summary>
    public class Condenser : MonoBehaviour, IGasReceiver, IGauge
    {
        private const float KelvinsAtZero = 273.15f;
        private const float DropInterval = 0.12f;

        // In liters, what does not find a place below is lost
        private const float Capacity = 0.005f;

        // The reading of the thermometer goes away without vapor, in seconds
        private const float VaporDuration = 1.5f;

        [SerializeField] private ToolSlot plate;
        [SerializeField] private Transform inlet;
        [SerializeField] private Transform inletEnd;
        [SerializeField] private Transform tip;
        [SerializeField] private Material dropMaterial;

        private GasTube _tube;
        private readonly LiquidPortion _drips = new(Capacity);
        private DropDisplay _drop;
        private float _wait;
        private float _vapor;
        private float _vaporSeconds;

        public GasTube GasTube => _tube ??= new GasTube(Receive);
        //Note: without a drop there is nothing that would forget it again
        public SecretContents Secrets => _drips.IsEmpty() ? null : _drips.Secrets;
        public Vector3 GasMouth => inlet.position;
        public Vector3 GasEnd => inletEnd.position;

        private IMixtureContainer Receiver => plate.IsFree ? null : plate.Tool.GetComponentInChildren<IMixtureContainer>();

        private void OnEnable()
        {
            GasTube.Open();
        }

        private void OnDisable()
        {
            GasTube.Close();
        }

        private void Receive(Mixture gas, float gasVolume)
        {
            var liquid = gas.Condense(gasVolume, Environment.Instance.Temperature, out var volume);
            if (liquid == null) return;
            (_vapor, _vaporSeconds) = (FindVaporTemperature(gas), VaporDuration);
            volume = Mathf.Min(volume, Capacity - _drips.GetVolume());
            if (volume > 0) ((IMixtureContainer)_drips).AddMixture(liquid, volume);
        }

        //Note: a thermometer in the vapor is wet, so it is as warm as what condenses on it. Salt water boils hotter than that
        public static float FindVaporTemperature(Mixture gas)
        {
            var temperature = gas.GetTemperature();
            var dewPoint = gas.GetDewPoint();
            return float.IsNaN(dewPoint) ? temperature : Mathf.Min(temperature, dewPoint);
        }

        public string GetReading()
        {
            var reading = _vaporSeconds > 0 ? $"vapor of {_vapor - KelvinsAtZero:0.0} °C" : "no vapor";
            if (Receiver is not { } receiver) return reading + ", nothing below";
            return Pouring.IsFull(receiver) ? reading + ", it is full below" : reading;
        }

        private void Update()
        {
            _drop?.Update();
            _vaporSeconds -= Time.deltaTime;
            _wait += Time.deltaTime;
            if (_wait < DropInterval || _drips.IsEmpty()) return;
            _wait = 0;
            if (_drips.GetVolume() < Pipet.Drop && _vaporSeconds > 0) return;

            var color = _drips.GetMixture().GetLiquidColor();
            var volume = _drips.GetVolume();
            var receiver = Receiver;
            if (receiver != null) Pouring.Pour(_drips, receiver, volume);
            _drips.Clear();
            _drop ??= new DropDisplay(transform, dropMaterial);
            _drop.Fall(tip.position, FindSurface(), color);
        }

        private Vector3 FindSurface()
        {
            var below = plate.IsFree ? null : plate.Tool.GetComponentInChildren<Vessel>();
            return new Vector3(tip.position.x, below == null ? plate.transform.position.y : below.Depth.y, tip.position.z);
        }
    }
}
