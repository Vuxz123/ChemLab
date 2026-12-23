using UnityEngine;

namespace com.ethnicthv.chemlab.client.api.core.game
{
    /// <summary>
    /// How a tool is held while it is used.
    /// </summary>
    public enum HandPose
    {
        Rest,
        /// <summary> Upside down over the target </summary>
        Tilt,
        /// <summary> With the tip in the target </summary>
        Dip,
        /// <summary> Upright above the target </summary>
        Over
    }

    /// <summary>
    /// A tool that can be used on something else while it is in the hand.
    /// </summary>
    public interface IHandTool
    {
        /// <param name="target"> What the player looks at </param>
        /// <param name="pose"> How to hold the tool while it is used </param>
        /// <returns> What it would do, null if nothing </returns>
        string GetUse(GameObject target, out HandPose pose);

        /// <summary>
        /// Called every frame while it is used.
        /// </summary>
        /// <param name="target"> What it is used on, it stays the same until the end </param>
        /// <param name="seconds"> Since the last frame </param>
        /// <param name="usedSeconds"> Since it is used, zero for the first frame </param>
        /// <returns> What to tell the player </returns>
        string Use(GameObject target, float seconds, float usedSeconds);

        void EndUse();
    }
}
