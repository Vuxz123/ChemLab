using UnityEngine;

namespace com.ethnicthv.chemlab.client.core.game
{
    /// <summary>
    /// Where the player looks, in degrees. A positive pitch looks down.
    /// </summary>
    public class PlayerView
    {
        public const float SteepestPitch = 80;

        public float Yaw { get; private set; }
        public float Pitch { get; private set; }

        public Quaternion Rotation => Quaternion.Euler(Pitch, Yaw, 0);

        public PlayerView(float yaw, float pitch)
        {
            Yaw = yaw;
            Pitch = Mathf.Clamp(pitch, -SteepestPitch, SteepestPitch);
        }

        /// <summary>
        /// Turn to the right and up.
        /// </summary>
        public void Turn(Vector2 angles)
        {
            Yaw = Mathf.Repeat(Yaw + angles.x, 360);
            Pitch = Mathf.Clamp(Pitch - angles.y, -SteepestPitch, SteepestPitch);
        }

        /// <summary>
        /// The level direction to walk in, for an input to the right and forward.
        /// </summary>
        public Vector3 GetDirection(Vector2 input)
        {
            input = Vector2.ClampMagnitude(input, 1);
            return Quaternion.Euler(0, Yaw, 0) * new Vector3(input.x, 0, input.y);
        }
    }
}
