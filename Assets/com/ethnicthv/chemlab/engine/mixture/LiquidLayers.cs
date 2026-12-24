namespace com.ethnicthv.chemlab.engine.mixture
{
    /// <summary>
    /// Two liquids that do not mix, the lighter one on top. The solids lie in the lower one. The volumes are in liters.
    /// </summary>
    public class LiquidLayers
    {
        public Mixture Upper { get; }
        public float UpperVolume { get; }
        public Mixture Lower { get; }
        public float LowerVolume { get; }

        public LiquidLayers(Mixture upper, float upperVolume, Mixture lower, float lowerVolume)
        {
            (Upper, UpperVolume, Lower, LowerVolume) = (upper, upperVolume, lower, lowerVolume);
        }
    }
}
