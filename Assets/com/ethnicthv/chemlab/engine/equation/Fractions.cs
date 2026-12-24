using System;

namespace com.ethnicthv.chemlab.engine.equation
{
    internal static class Fractions
    {
        /// <returns> The greatest common divisor, never below 0 </returns>
        public static int GetDivisor(int first, int second)
        {
            return second == 0 ? Math.Abs(first) : GetDivisor(second, first % second);
        }

        public static int GetMultiple(int first, int second)
        {
            return Math.Abs(first / GetDivisor(first, second) * second);
        }
    }
}
