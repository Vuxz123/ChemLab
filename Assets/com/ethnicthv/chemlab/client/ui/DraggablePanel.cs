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
            var mousePosition = Input.mousePosition;
            mousePosition.z = 10.0f; //distance of the plane from the camera
            mousePosition = Camera.main.ScreenToWorldPoint(mousePosition);
            _pointerOffset = mousePosition - position;
            
            //Note: set mainPanel as LastSibling
            mainPanel.transform.SetAsLastSibling();
        }
        
        public void OnDrag(PointerEventData eventData)
        {
            if (mainPanel == null) return;
            var mousePosition = Input.mousePosition;
            mousePosition.z = 10.0f; //distance of the plane from the camera
            mousePosition = Camera.main.ScreenToWorldPoint(mousePosition);
            mainPanel.position = mousePosition - _pointerOffset;
        }
    }
}
