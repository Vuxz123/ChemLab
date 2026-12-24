using System;
using System.Collections.Generic;
using System.Runtime.ExceptionServices;
using com.ethnicthv.chemlab.engine.api;
using com.ethnicthv.chemlab.engine.reaction;
using Unity.Jobs;
using Unity.Profiling;

namespace com.ethnicthv.chemlab.engine
{
    public static class ChemicalTickerHandler
    {
        /// <summary>
        /// Below this number of parallel tickers, waking the worker threads costs more than it saves.
        /// </summary>
        public const int MinimumParallelTickers = 4;

        private static readonly List<IChemicalTicker> Mixtures = new();
        private static readonly List<IParallelTicker> ParallelTickers = new();
        private static Exception _simulationException;

        //Note: shown in the Profiler
        private static readonly ProfilerMarker SimulateMarker = new("Chemlab.Simulate");
        private static readonly ProfilerMarker PresentMarker = new("Chemlab.Present");

        private struct SimulateJob : IJobParallelFor
        {
            public void Execute(int index)
            {
                try
                {
                    ParallelTickers[index].SimulateTick();
                }
                catch (Exception e)
                {
                    //Note: Unity only logs the exceptions of a job, so keep it for the main thread
                    _simulationException = e;
                }
            }
        }
        
        public static void AddTicker(IChemicalTicker tickerHandler)
        {
            Mixtures.Add(tickerHandler);
        }
        
        public static void RemoveTicker(IChemicalTicker tickerHandler)
        {
            Mixtures.Remove(tickerHandler);
        }
        
        public static void TickAll()
        {
            using (SimulateMarker.Auto()) SimulateParallelTickers();

            using var _ = PresentMarker.Auto();
            foreach (var ticker in Mixtures)
            {
                if (ticker is IParallelTicker parallelTicker) parallelTicker.PresentTick();
                else ticker.Tick();
            }
        }

        private static void SimulateParallelTickers()
        {
            ParallelTickers.Clear();
            foreach (var ticker in Mixtures)
            {
                if (ticker is not IParallelTicker parallelTicker) continue;
                parallelTicker.PrepareTick();
                ParallelTickers.Add(parallelTicker);
            }

            //Note: some generated reactions are not made for several threads
            if (ParallelTickers.Count < MinimumParallelTickers || ReactionProgram.Instance.NeedsNewChecks)
            {
                foreach (var ticker in ParallelTickers)
                {
                    ticker.SimulateTick();
                }

                return;
            }

            _simulationException = null;
            new SimulateJob().Schedule(ParallelTickers.Count, 1).Complete();
            if (_simulationException != null) ExceptionDispatchInfo.Capture(_simulationException).Throw();
        }
        
    }
}