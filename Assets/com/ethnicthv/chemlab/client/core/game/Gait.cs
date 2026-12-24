using UnityEngine;

namespace com.ethnicthv.chemlab.client.core.game
{
    /// <summary>
    /// How the player walks: speeds up and slows down in a moment, and moves the head with every step.
    /// </summary>
    public class Gait
    {
        // 15 units are one meter
        public const float StepLength = 11;

        // How fast the speed changes, per second. Stopping is faster, so that the player stands where they want.
        private const float Start = 11;
        private const float Stop = 16;

        private const float BobHeight = 0.2f;
        private const float BobWidth = 0.12f;
        private const float BobSpeed = 28;
        private const float BobChange = 9;
        private const float StandingSpeed = 1;

        private float _distance;
        private float _strength;

        public Vector3 Velocity { get; private set; }

        /// <summary> Where the eyes are, to the right and up from where they are while standing </summary>
        public Vector2 Bob
        {
            get
            {
                var phase = Mathf.PI * _distance / StepLength;
                return _strength * new Vector2(BobWidth * Mathf.Sin(phase), -BobHeight * Mathf.Cos(2 * phase));
            }
        }

        /// <param name="goal"> The velocity that the player wants </param>
        /// <param name="seconds"> Since the last time </param>
        public Vector3 Accelerate(Vector3 goal, float seconds)
        {
            var rate = goal.sqrMagnitude < Velocity.sqrMagnitude ? Stop : Start;
            Velocity = Vector3.Lerp(Velocity, goal, 1 - Mathf.Exp(-rate * seconds));
            if (goal == Vector3.zero && Velocity.magnitude < 0.05f) Velocity = Vector3.zero;
            return Velocity;
        }

        /// <param name="speed"> How fast the player really moved, which is slower at a wall </param>
        /// <param name="seconds"> Since the last time </param>
        /// <returns> Whether a foot touched the floor </returns>
        public bool Move(float speed, float seconds)
        {
            var isWalking = speed > StandingSpeed;
            var strength = isWalking ? Mathf.Clamp01(speed / BobSpeed) : 0;
            _strength = Mathf.MoveTowards(Mathf.Lerp(_strength, strength, 1 - Mathf.Exp(-BobChange * seconds)), strength, 0.01f * seconds);
            if (!isWalking) return false;

            var steps = Mathf.Floor(_distance / StepLength);
            _distance += speed * seconds;
            var isStep = Mathf.Floor(_distance / StepLength) > steps;
            //Note: after a left and a right step it starts again
            _distance = Mathf.Repeat(_distance, 2 * StepLength);
            return isStep;
        }
    }
}
