using System;
using System.Collections.Generic;
using com.ethnicthv.chemlab.engine.mixture;

namespace com.ethnicthv.chemlab.client.game
{
    /// <summary>
    /// Leads the gas that one bottle releases into another one. Every bottle has one, that can be connected or not.
    /// </summary>
    public class GasTube
    {
        private readonly Action<Mixture, float> _receive;
        private GasTube _target;
        private bool _isClosed;
        private Mixture _gas;
        private float _volume;

        /// <param name="receive"> Called with a gas and its volume when another tube leads it to this one </param>
        public GasTube(Action<Mixture, float> receive)
        {
            _receive = receive;
        }

        /// <summary> Null if it is not connected </summary>
        public GasTube Target => _target is { _isClosed: false } ? _target : null;

        public bool IsConnected => Target != null;

        /// <summary>
        /// A gas must not come back to where it started.
        /// </summary>
        public bool CanLeadTo(GasTube other)
        {
            for (var tube = other; tube != null; tube = tube.Target)
            {
                if (tube == this) return false;
            }

            return true;
        }

        public void LeadTo(GasTube other)
        {
            if (CanLeadTo(other)) _target = other;
        }

        public void Detach()
        {
            _target = null;
            _gas = null;
        }

        /// <summary>
        /// The bottle is gone, so nothing can be led to it anymore.
        /// </summary>
        public void Close()
        {
            _isClosed = true;
            Detach();
        }

        public void Open()
        {
            _isClosed = false;
        }

        /// <summary>
        /// Keep the gas of this tick until <see cref="Deliver"/>, as the other bottle can be simulated at the same time.
        /// </summary>
        /// <param name="gas"> Null if there is none. More of it can come in the same tick </param>
        public void Put(Mixture gas, float volume)
        {
            if (gas == null || volume <= 0) return;
            (_gas, _volume) = _gas == null
                ? (gas, volume)
                : Mixture.Mix(new Dictionary<Mixture, float> { { _gas, _volume }, { gas, volume } });
        }

        /// <returns> The gas that went through, null if there was none </returns>
        public Mixture Deliver()
        {
            var gas = _gas;
            _gas = null;
            if (gas == null || !IsConnected) return null;

            Target._receive(gas, _volume);
            return gas;
        }
    }
}
