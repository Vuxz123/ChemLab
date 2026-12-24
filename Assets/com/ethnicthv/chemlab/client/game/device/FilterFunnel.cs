using System;
using System.Collections.Generic;
using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.core.game;

namespace com.ethnicthv.chemlab.client.game.device
{
    /// <summary>
    /// A funnel with paper that lets the liquid through and keeps the solids.
    /// </summary>
    public class FilterFunnel : StandVessel, IGauge, IInteractablePlugin
    {
        // In liters per second
        private const float Rate = 0.006f;

        public void OnGetOptions(ref List<(string name, Action onClick)> options)
        {
            if (!Content.IsEmpty()) options.Add(("Take new paper", Content.Clear));
        }

        public string GetReading()
        {
            if (Content.IsEmpty()) return "the paper is clean";
            var solid = Content.FindSolid();
            var grams = solid == null ? 0 : Content.GetVolume() * Content.GetMixture().GetMoles(solid) * solid.GetMass();
            var reading = grams < 0.01f ? "no solid on the paper" : $"{grams:0.00} g {MoleculeNames.Get(Translator.Instance, solid)}";
            return Receiver == null ? reading + ", nothing below" : reading;
        }

        private void Update()
        {
            if (!CanFlow)
            {
                HideStream();
                return;
            }

            //Note: the paper holds everything that is solid, whether it has settled or not
            Content.Settle();
            if (Content.GetPourableVolume() > 0) Run(Rate);
            else HideStream();
        }
    }
}
