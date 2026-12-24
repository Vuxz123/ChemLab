using UnityEngine;

namespace com.ethnicthv.chemlab.client.game
{
    /// <summary>
    /// Something that a tube can lead a gas into.
    /// </summary>
    public interface IGasReceiver
    {
        GasTube GasTube { get; }

        /// <summary> Where the tube goes in </summary>
        Vector3 GasMouth { get; }

        /// <summary> Where the tube ends inside </summary>
        Vector3 GasEnd { get; }
    }
}
