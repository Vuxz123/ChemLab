using com.ethnicthv.chemlab.engine.mixture;

namespace com.ethnicthv.chemlab.client.game.tool
{
    /// <summary>
    /// Hold its tip into a liquid to read the pH. It keeps the last value, so that it can be read outside too.
    /// </summary>
    public class PhMeter : Probe
    {
        private const float Neutral = 7;

        protected override float GetRest(float last) => last == 0 ? Neutral : last;

        protected override bool TryMeasure(Mixture mixture, out float value) => mixture.TryGetPH(out value);

        protected override string Format(float value) => $"pH {value:0.00}";
    }
}
