using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.engine.mixture;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.game.tool
{
    /// <summary>
    /// Turns red in an acid and blue in a base. A new strip is used each time.
    /// </summary>
    public class LitmusPaper : HandheldTool
    {
        private const float Neutral = 7;

        // Further from neutral than this, the color can be told
        private const float Uncertainty = 1;

        [SerializeField] private Renderer tip;

        public Color Color => tip.material.color;

        private void Awake()
        {
            Show(Neutral);
        }

        public override string GetUse(GameObject target, out HandPose pose)
        {
            pose = HandPose.Dip;
            return target.GetComponentInParent<IMixtureContainer>() is { } liquid && !liquid.IsEmpty() ? "Dip the paper" : null;
        }

        public override string Use(GameObject target, float seconds, float usedSeconds)
        {
            var liquid = target.GetComponentInParent<IMixtureContainer>();
            if (liquid.IsEmpty() || !liquid.GetMixture().TryGetPH(out var ph)) return "The paper needs water";
            Show(ph);
            if (ph < Neutral - Uncertainty) return "It turns red: an acid";
            return ph > Neutral + Uncertainty ? "It turns blue: a base" : "It stays violet: neutral";
        }

        private void Show(float ph)
        {
            tip.material.color = Indicator.Litmus.GetColor(ph, out _);
        }

        private void OnDestroy()
        {
            Destroy(tip.material);
        }
    }
}
