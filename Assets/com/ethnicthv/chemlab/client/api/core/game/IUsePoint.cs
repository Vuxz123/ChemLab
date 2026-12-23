using UnityEngine;

namespace com.ethnicthv.chemlab.client.api.core.game
{
    /// <summary>
    /// Something where a tool is used at another place than at its top.
    /// </summary>
    public interface IUsePoint
    {
        Vector3 GetUsePoint(HandPose pose);
    }
}
