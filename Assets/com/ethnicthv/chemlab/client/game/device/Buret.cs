using System;
using System.Collections.Generic;
using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.game.effect;
using com.ethnicthv.chemlab.client.game.tool;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.game.device
{
    /// <summary>
    /// A tube with a scale and a tap, in a stand. Its liquid falls into what stands below, drop by drop or in a stream.
    /// The scale starts at the top, so it shows how much was let out.
    /// </summary>
    public class Buret : TapVessel, IGauge, IInteractablePlugin
    {
        private const float DropInterval = 0.35f;

        // In liters per second
        private const float StreamRate = 0.002f;

        private DropDisplay _drop;
        private bool _isStream;
        private float _wait;

        protected override string OpenOperation => _isStream ? "Open the tap" : "Open the tap a little";

        protected override void Open() => Open(_isStream);

        /// <param name="isStream"> Whether it runs, or falls in drops </param>
        public void Open(bool isStream)
        {
            if (!CanFlow) return;
            _isStream = isStream;
            _wait = DropInterval;
            OpenTap();
        }

        public void LetOneDropFall()
        {
            Close();
            if (CanFlow) LetDropFall();
        }

        public void OnGetOptions(ref List<(string name, Action onClick)> options)
        {
            if (!CanFlow) return;
            options.Add(("One drop", LetOneDropFall));
            options.Add(("Drop by drop", () => Open(false)));
            options.Add(("Let it run", () => Open(true)));
        }

        public string GetReading()
        {
            if (Content.IsEmpty()) return "the buret is empty";
            var reading = $"{1000 * (Content.GetMaxVolume() - Content.GetVolume()):0.00} mL on the scale";
            return Receiver == null ? reading + ", nothing below" : reading;
        }

        protected override void Update()
        {
            _drop?.Update();
            base.Update();
        }

        protected override void Flow()
        {
            if (_isStream)
            {
                Run(StreamRate);
                return;
            }

            HideStream();
            _wait += Time.deltaTime;
            if (_wait >= DropInterval) LetDropFall();
        }

        private void LetDropFall()
        {
            _wait = 0;
            var color = Content.GetPourableMixture().GetLiquidColor();
            if (Pouring.Pour(Content, Receiver, Pipet.Drop) <= 0) return;
            _drop ??= new DropDisplay(transform, vessel.TubeMaterial);
            _drop.Fall(tip.position, FindSurface(), color);
        }
    }
}
