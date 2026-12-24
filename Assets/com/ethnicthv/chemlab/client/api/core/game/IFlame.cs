using UnityEngine;

namespace com.ethnicthv.chemlab.client.api.core.game
{
    public interface IFlame
    {
        bool IsLit { get; }

        /// <summary>
        /// Something in the flame changes its color. Call it every frame.
        /// </summary>
        /// <param name="strength"> From 0 to 1 </param>
        void Tint(Color color, float strength);
    }
}
