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
    }
}
