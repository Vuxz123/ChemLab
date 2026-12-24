using UnityEngine;

namespace com.ethnicthv.chemlab.client.core.game.hand
{
    /// <summary>
    /// Something that can move with the tools that stand on it, as a drawer.
    /// </summary>
    public class MovingSurface : MonoBehaviour
    {
        /// <summary> Whether nothing can get past it, as a closed lid </summary>
        public virtual bool IsClosed => false;

        /// <summary> Whether the player has to open it to get past it </summary>
        public virtual bool StopsPlayer => false;
    }
}
