using System;
using UnityEngine;

namespace com.ethnicthv.chemlab.engine
{
    public class ChemicalThread : MonoBehaviour
    {
        private readonly TickClock _clock = new();
        private bool _running;

        public void StartTick()
        {
            TickClock.Reset();
            _running = true;
        }

        public void Stop()
        {
            _running = false;
        }
        
        private void Update()
        {
            if (!_running) return;
            var ticks = _clock.Advance(Time.deltaTime);
            for (var i = 0; i < ticks; i++) Tick();
        }
        
        private void Tick()
        {
            try {
                PerformChemicalUpdates();
            } catch (Exception e) {
                Debug.LogError("Error in chemical thread: " + e.Message + "\n" + e.StackTrace);
                throw;
            }
        }

        private static void PerformChemicalUpdates()
        {
            ChemicalTickerHandler.TickAll();
            TickClock.CountTick();
        }
    }
}