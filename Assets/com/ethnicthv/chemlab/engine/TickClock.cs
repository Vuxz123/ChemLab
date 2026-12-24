using System;

namespace com.ethnicthv.chemlab.engine
{
    /// <summary>
    /// Tells how many ticks each frame has to do, so that the chemistry is as fast at every frame rate, and how much time of
    /// the laboratory goes by in each of them. Many reactions take hours, so that time can be made faster.
    /// </summary>
    public sealed class TickClock
    {
        public const float SecondsPerTick = 0.05f;

        /// <summary>
        /// After a longer frame, the chemistry falls behind. Otherwise the ticks would make the next frame even longer.
        /// </summary>
        public const int MaxTicksPerFrame = 4;

        // In seconds. In a longer step, a hot plate would heat a glass too far before it can cool down
        private const float LongestStep = 10;

        public const float FastestSpeed = 3600;

        /// <summary> What a second of the player can be: a second, a minute or an hour </summary>
        public static readonly float[] Speeds = { 1, 60, FastestSpeed };

        private static float _speed = 1;

        /// <summary>
        /// How many seconds of the laboratory go by in one of the player. Only change it on the main thread, not during a tick.
        /// </summary>
        public static float Speed
        {
            get => _speed;
            set => _speed = Math.Clamp(value, 1, FastestSpeed);
        }

        /// <summary> The seconds that went by in the laboratory since the engine started </summary>
        public static double LabTime { get; private set; }

        /// <summary> The seconds of the laboratory in a tick </summary>
        public static float LabSecondsPerTick => SecondsPerTick * _speed;

        /// <summary>
        /// In how many steps a tick has to be simulated.
        /// </summary>
        /// <param name="seconds"> How long each of them is </param>
        /// <param name="longest"> The most seconds that a step can take </param>
        public static int GetSteps(out float seconds, float longest = LongestStep)
        {
            var steps = Math.Max(1, (int)Math.Ceiling(LabSecondsPerTick / longest));
            seconds = LabSecondsPerTick / steps;
            return steps;
        }

        /// <summary> Call it once after each tick </summary>
        public static void CountTick()
        {
            LabTime += LabSecondsPerTick;
        }

        /// <summary> Start again with the normal speed </summary>
        public static void Reset()
        {
            _speed = 1;
            LabTime = 0;
        }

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
