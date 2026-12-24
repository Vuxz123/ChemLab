namespace com.ethnicthv.chemlab.engine
{
    /// <summary>
    /// Tells how many ticks each frame has to do, so that the chemistry is as fast at every frame rate.
    /// </summary>
    public sealed class TickClock
    {
        public const float SecondsPerTick = 0.05f;

        /// <summary>
        /// After a longer frame, the chemistry falls behind. Otherwise the ticks would make the next frame even longer.
        /// </summary>
        public const int MaxTicksPerFrame = 4;

        private double _seconds;

        /// <param name="seconds"> How long the last frame took </param>
        /// <returns> The ticks to do now </returns>
        public int Advance(float seconds)
        {
            _seconds += seconds;
            var ticks = (int)(_seconds / SecondsPerTick);
            if (ticks > MaxTicksPerFrame)
            {
                _seconds = 0;
                return MaxTicksPerFrame;
            }

            _seconds -= ticks * (double)SecondsPerTick;
            return ticks;
        }
    }
}
