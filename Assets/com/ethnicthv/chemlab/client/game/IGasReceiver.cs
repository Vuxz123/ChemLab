using com.ethnicthv.chemlab.client.game.room;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.game
{
    /// <summary>
    /// Something that a tube can lead a gas into.
    /// </summary>
    public interface IGasReceiver
    {
        GasTube GasTube { get; }

        /// <summary> What in it the player still has to find out. Null if there is nothing that remembers it </summary>
        SecretContents Secrets => null;

        /// <summary> Where the tube goes in </summary>
        Vector3 GasMouth { get; }

        /// <summary> Where the tube ends inside </summary>
        Vector3 GasEnd { get; }
    }
}
