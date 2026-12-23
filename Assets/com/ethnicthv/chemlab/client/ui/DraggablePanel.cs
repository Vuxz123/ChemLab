using UnityEngine;
using UnityEngine.EventSystems;

namespace com.ethnicthv.chemlab.client.ui
{
    public class DraggablePanel : MonoBehaviour, IDragHandler, IBeginDragHandler
    {
        public RectTransform mainPanel;
        
        private Vector3 _pointerOffset;
        private RectTransform _canvasRectTransform;

        public void OnBeginDrag(PointerEventData eventData)
        {
            var position = mainPanel.position;
            _pointerOffset = PointerPosition.OnCanvas(this, Input.mousePosition) - position;
            
            //Note: set mainPanel as LastSibling
            mainPanel.transform.SetAsLastSibling();
        }
        
        public void OnDrag(PointerEventData eventData)
        {
            if (mainPanel == null) return;
            mainPanel.position = PointerPosition.OnCanvas(this, Input.mousePosition) - _pointerOffset;
        }
    }
}
