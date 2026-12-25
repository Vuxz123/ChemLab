using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.core.game.hand;
using com.ethnicthv.chemlab.client.game.effect;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.game.tool
{
    /// <summary>
    /// What can be done with a container in the hand: pour it out, fill it at the tap, or hold it over a flame.
    /// </summary>
    [RequireComponent(typeof(Vessel))]
    public class PouringTool : MonoBehaviour, IHandTool
    {
        // Mixing is slow, so it is not done every frame. In seconds.
        private const float Step = 0.05f;

        // In watts and kelvins
        private const float FlamePower = 1500;
        private const float FlameTemperature = 1300;

        private const float StreamHeight = 0.25f;
        private const float LitersPerSecondOfThickStream = 0.3f;

        private Vessel _vessel;
        private LineRenderer _stream;
        private LoopSound _sound;
        private float _wait;
        private float _total;
        private bool _isHeated;

        private IMixtureContainer _liquid => GetComponent<ILiquidSource>()?.GetLiquid();

        private void Awake()
        {
            _vessel = GetComponent<Vessel>();
        }

        public string GetUse(GameObject target, out HandPose pose)
        {
            pose = HandPose.Tilt;
            var liquid = _liquid;
            if (target.GetComponentInParent<IFlame>() is { IsLit: true })
            {
                pose = HandPose.Over;
                return TryGetComponent<IHeatable>(out _) && liquid is { } content && !content.IsEmpty() ? "Heat over the flame" : null;
            }

            var sink = target.GetComponentInParent<Sink>();
            if (sink != null && sink.IsOpen)
            {
                pose = HandPose.Over;
                return CanFill(liquid) ? "Fill with water" : null;
            }

            if (liquid == null || liquid.IsEmpty() || liquid.GetPourableVolume() <= 0) return null;
            if (sink != null) return "Pour away";
            var other = target.GetComponentInParent<IMixtureContainer>();
            return other != null && other != liquid ? "Pour" : null;
        }

        public string Use(GameObject target, float seconds, float usedSeconds)
        {
            if (usedSeconds <= 0)
            {
                _total = 0;
                _wait = Step;
            }

            if (target.GetComponentInParent<IFlame>() != null) return Heat();

            _wait += seconds;
            if (_wait < Step) return _total > 0 ? GetMessage() : null;
            var rate = Pouring.GetRate(usedSeconds);
            var amount = rate * _wait;
            _wait = 0;

            var liquid = _liquid;
            var sink = target.GetComponentInParent<Sink>();
            if (sink != null && sink.IsOpen)
            {
                _total += Pouring.Pour(sink.Water, liquid, Sink.Flow * Step);
                return Pouring.IsFull(liquid) ? "It is full" : $"{1000 * liquid.GetVolume():0} mL";
            }

            var color = liquid.IsEmpty() ? Color.clear : liquid.GetPourableMixture().GetLiquidColor();
            float poured;
            if (sink != null) poured = PourAway(liquid, amount);
            else
            {
                var other = target.GetComponentInParent<IMixtureContainer>();
                poured = Pouring.Pour(liquid, other, amount);
                if (poured <= 0 && Pouring.IsFull(other))
                {
                    HideStream();
                    return $"Poured {1000 * _total:0} mL, it is full";
                }
            }

            _total += poured;
            if (poured > 0) ShowStream(target, color, rate);
            else HideStream();
            return GetMessage();
        }

        public void EndUse()
        {
            HideStream();
            if (_isHeated) GetComponent<IHeatable>().SetHeatPower(0);
            _isHeated = false;
        }

        private bool CanFill(IMixtureContainer liquid)
        {
            //Note: nothing can be put into a jar of the laboratory
            return liquid != null && TryGetComponent<IMixtureContainer>(out _) && !Pouring.IsFull(liquid);
        }

        private string Heat()
        {
            var liquid = _liquid;
            if (!_isHeated) GetComponent<IHeatable>().SetHeatPower(FlamePower, FlameTemperature);
            _isHeated = true;
            return liquid.IsEmpty() ? "It is empty" : $"{liquid.GetMixture().GetTemperature() - 273.15f:0} °C";
        }

        private static float PourAway(IMixtureContainer liquid, float amount)
        {
            if (liquid.IsEmpty()) return 0;
            amount = Mathf.Min(amount, liquid.GetPourableVolume());
            if (amount > 0) liquid.TakeVolume(amount);
            return amount;
        }

        private string GetMessage()
        {
            return _total < 0.01f ? $"Poured {1000 * _total:0.0} mL" : $"Poured {1000 * _total:0} mL";
        }

        private void ShowStream(GameObject target, Color color, float rate)
        {
            if (_stream == null)
            {
                _stream = Stream.Create(transform, _vessel.TubeMaterial);
                _sound = LoopSound.Create(transform, EffectAssets.Instance.pour);
            }

            _sound.Volume = Mathf.Lerp(0.15f, 0.8f, Mathf.Sqrt(rate / LitersPerSecondOfThickStream));
            color.a = Mathf.Max(color.a, 0.6f);
            var width = Mathf.Lerp(0.04f, 0.22f, Mathf.Sqrt(rate / LitersPerSecondOfThickStream));
            Stream.Show(_stream, _vessel.FindLowestOfRim(), FindSurface(target), color, width);
        }

        //Note: just inside the mouth, or on the bottom of the sink
        private static Vector3 FindSurface(GameObject target)
        {
            var vessel = target.GetComponentInParent<Vessel>();
            if (vessel != null) return vessel.Depth;
            var sink = target.GetComponentInParent<Sink>();
            if (sink != null) return sink.Drain;
            return ToolPlace.GetTop(target) + Vector3.down * StreamHeight;
        }

        private void HideStream()
        {
            if (_stream == null) return;
            _stream.enabled = false;
            _sound.Volume = 0;
        }

        private void OnDisable()
        {
            HideStream();
        }
    }
}
