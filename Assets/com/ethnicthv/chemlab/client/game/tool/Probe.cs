using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.engine.mixture;
using TMPro;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.game.tool
{
    /// <summary>
    /// Hold its tip into a liquid to read a value on its display, that follows slowly.
    /// </summary>
    public abstract class Probe : HandheldTool
    {
        [SerializeField] private TextMeshPro display;
        [Tooltip("How fast it follows, per second")]
        [SerializeField] private float speed = 3;

        private float _shown;
        private float _target;

        /// <returns> What it shows outside of a liquid </returns>
        /// <param name="last"> What it showed last </param>
        protected abstract float GetRest(float last);

        /// <returns> Whether this can be measured in this liquid </returns>
        protected abstract bool TryMeasure(Mixture mixture, out float value);

        protected abstract string Format(float value);

        private void Start()
        {
            _shown = _target = GetRest(0);
        }

        private void Update()
        {
            _shown = Mathf.Lerp(_target, _shown, Mathf.Exp(-speed * Time.deltaTime));
            display.text = Format(_shown);
        }

        public override string GetUse(GameObject target, out HandPose pose)
        {
            pose = HandPose.Dip;
            return target.GetComponentInParent<IMixtureContainer>() is { } liquid && !liquid.IsEmpty() ? "Measure" : null;
        }

        public override string Use(GameObject target, float seconds, float usedSeconds)
        {
            var liquid = target.GetComponentInParent<IMixtureContainer>();
            if (liquid.IsEmpty()) _target = GetRest(_target);
            else if (TryMeasure(liquid.GetMixture(), out var value)) _target = value;
            else return "It needs a liquid with water";
            return Format(_shown);
        }

        public override void EndUse()
        {
            _target = GetRest(_target);
        }
    }
}
