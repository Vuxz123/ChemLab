using com.ethnicthv.chemlab.engine.mixture;
using Environment = com.ethnicthv.chemlab.client.core.game.Environment;

namespace com.ethnicthv.chemlab.client.game.tool
{
    /// <summary>
    /// Hold its tip into a liquid to read the temperature.
    /// </summary>
    public class Thermometer : Probe
    {
        private const float Zero = 273.15f;

        protected override float GetRest(float last) => Environment.Instance.Temperature;

        protected override bool TryMeasure(Mixture mixture, out float value)
        {
            value = mixture.GetTemperature();
            return true;
        }

        protected override string Format(float value) => $"{value - Zero:0.0} °C";
    }
}
