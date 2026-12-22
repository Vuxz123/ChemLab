using com.ethnicthv.chemlab.client.api.ui;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.ui
{
    /// <summary>
    /// A panel that comes to the front of its siblings when it opens.
    /// </summary>
    public abstract class PanelController : MonoBehaviour, IOpenablePanel, ICloseablePanel
    {
        public virtual void OpenPanel()
        {
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
        }

        public virtual void ClosePanel()
        {
            gameObject.SetActive(false);
        }
    }
}
