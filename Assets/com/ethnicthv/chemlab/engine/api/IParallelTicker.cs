namespace com.ethnicthv.chemlab.engine.api
{
    /// <summary>
    /// A ticker whose heavy part can run on a worker thread, at the same time as the one of other tickers.
    /// </summary>
    public interface IParallelTicker : IChemicalTicker
    {
        /// <summary>
        /// Read what the simulation needs from Unity. Runs on the main thread.
        /// </summary>
        void PrepareTick();

        /// <summary>
        /// Advance the simulation. Runs on any thread: it must not use Unity objects, nor data of another ticker.
        /// </summary>
        void SimulateTick();

        /// <summary>
        /// Show the result. Runs on the main thread.
        /// </summary>
        void PresentTick();
    }
}
