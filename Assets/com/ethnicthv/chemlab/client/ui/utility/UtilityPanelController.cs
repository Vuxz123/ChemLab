using com.ethnicthv.chemlab.client.api.ui;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.ui.utility
{
    /// <summary>
    /// A panel of the Utility Layer: the layer, which is its parent, opens and closes with it.
    /// </summary>
    public abstract class UtilityPanelController : MonoBehaviour, IOpenablePanel, ICloseablePanel
    {
        public virtual void OpenPanel()
        {
            transform.parent.gameObject.SetActive(true);
            gameObject.SetActive(true);
        }

        public virtual void ClosePanel()
        {
            transform.parent.gameObject.SetActive(false);
            gameObject.SetActive(false);
        }
    }
}
