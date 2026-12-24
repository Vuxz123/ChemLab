using System;
using System.Linq;
using com.ethnicthv.chemlab.engine;

namespace com.ethnicthv.chemlab.client.game.device
{
    /// <summary>
    /// The time in the laboratory. It can go by faster than for the player, as many reactions take hours.
    /// </summary>
    public static class LabTime
    {
        private const int StartHour = 8;
        private const int SecondsPerHour = 3600;
        private const int SecondsPerDay = 24 * SecondsPerHour;

        public static bool IsFast => TickClock.Speed > 1;

        /// <summary> The seconds since the midnight before the player came </summary>
        public static double Now => StartHour * SecondsPerHour + TickClock.LabTime;

        /// <summary> The next faster speed, and after the fastest one the normal one </summary>
        public static float NextSpeed => TickClock.Speeds.FirstOrDefault(speed => speed > TickClock.Speed) is var next && next > 0
            ? next
            : TickClock.Speeds[0];

        public static void ChangeSpeed()
        {
            TickClock.Speed = NextSpeed;
        }

        /// <returns> As "1 s = 1 min" </returns>
        public static string DescribeSpeed(float speed)
        {
            if (speed <= 1) return "Normal time";
            return speed < SecondsPerHour ? $"1 s = {speed / 60:0.#} min" : $"1 s = {speed / SecondsPerHour:0.#} h";
        }

        /// <param name="seconds"> See <see cref="Now"/> </param>
        /// <returns> As "Day 1, 08:05" </returns>
        public static string Format(double seconds)
        {
            var minutes = (long)Math.Floor(seconds / 60);
            return $"Day {minutes / (24 * 60) + 1}, {minutes / 60 % 24:00}:{minutes % 60:00}";
        }

        /// <returns> How far each hand of a clock is turned, in degrees </returns>
        public static (float Hour, float Minute, float Second) GetHands(double seconds)
        {
            return (GetTurn(SecondsPerDay / 2), GetTurn(SecondsPerHour), GetTurn(60));

            float GetTurn(int secondsPerTurn) => (float)(seconds % secondsPerTurn / secondsPerTurn * 360);
        }
    }
}
