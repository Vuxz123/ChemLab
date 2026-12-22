using UnityEngine;
using UnityEngine.EventSystems;

namespace com.ethnicthv.chemlab.client.ui.compound
{
    public class CompoundViewDragger : MonoBehaviour, IDragHandler, IScrollHandler
    {
        public Camera mainCamera;
        public Transform cameraBox;
        [SerializeField] private float rotateSpeed = 100f;
        [SerializeField] private float zoomSpeed = 10f;
        
        public void OnDrag(PointerEventData eventData)
        {
            //Note: rotate the main Camera
            var transform1 = cameraBox;
            var x = eventData.delta.x * rotateSpeed * Mathf.Deg2Rad;
            var y = eventData.delta.y * rotateSpeed * Mathf.Deg2Rad;

            transform1.Rotate(Vector3.up, y);
            transform1.Rotate(Vector3.right, -x);
        }

        public void OnScroll(PointerEventData eventData)
        {
            MoleculeCamera.Zoom(mainCamera, eventData.scrollDelta.y * zoomSpeed);
        }
    }
}