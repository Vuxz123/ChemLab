using System;
using System.Collections.Generic;
using com.ethnicthv.chemlab.client.api.core.game;

namespace com.ethnicthv.chemlab.client.game.device
{
    /// <summary>
    /// Separates two liquids that do not mix: the lower one runs out first.
    /// </summary>
    public class SeparatoryFunnel : TapVessel, IGauge, IInteractablePlugin
    {
        // In liters per second
        private const float Rate = 0.01f;

        private bool _stopsAtNextLayer;

        protected override void Open() => Open(false);

        /// <param name="stopsAtNextLayer"> Whether it closes when the lower liquid is gone </param>
        public void Open(bool stopsAtNextLayer)
        {
            if (!CanFlow) return;
            _stopsAtNextLayer = stopsAtNextLayer;
            OpenTap();
        }

        public void OnGetOptions(ref List<(string name, Action onClick)> options)
        {
            if (!CanFlow) return;
            if (Content.Layers != null) options.Add(("Let out the lower layer", () => Open(true)));
            options.Add(("Let everything out", () => Open(false)));
        }

        public string GetReading()
        {
            if (Content.IsEmpty()) return "the funnel is empty";
            var reading = Content.Layers is { } layers
                ? $"{1000 * layers.UpperVolume:0.0} mL above {1000 * layers.LowerVolume:0.0} mL"
                : $"{1000 * Content.GetVolume():0.0} mL";
            return Receiver == null ? reading + ", nothing below" : reading;
        }

        protected override void Flow()
        {
            if (!_stopsAtNextLayer)
            {
                Run(Rate);
                return;
            }

            if (Content.Layers is { } layers) Run(Rate, layers.LowerVolume);
            else Close();
        }
    }
}
