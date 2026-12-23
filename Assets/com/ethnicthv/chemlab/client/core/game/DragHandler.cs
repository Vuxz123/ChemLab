using System;
using System.Collections;
using com.ethnicthv.chemlab.client.api.core.game;
using UnityEngine;
using UnityEngine.EventSystems;

namespace com.ethnicthv.chemlab.client.core.game
{
    /// <summary>
    /// Moves an instrument over the tables and shelves with the pointer, until it is dropped or the pointer enters the
    /// UI. Between them it is carried in front of the player.
    /// </summary>
    public class DragHandler
    {
        // From the eyes to what is carried
        private const float CarryDistance = 14;

        private readonly MonoBehaviour _coroutineRunner;
        private readonly LayerMask _draggableLayer;
        private readonly LayerMask _tableLayer;
        private readonly float _dragVelocity;
        private readonly Action<IInteractable, GameObject> _onDroppedOnto;

        private Coroutine _coroutine;
        private Vector3 _velocity = Vector3.zero;
        private IInteractable _interactable;
        private GameObject _gameObject;
        private int _originalLayer;
        private Vector3 _lastPlace;

        public DragHandler(MonoBehaviour coroutineRunner, LayerMask draggableLayer, LayerMask tableLayer,
            float dragVelocity, Action<IInteractable, GameObject> onDroppedOnto)
        {
            _coroutineRunner = coroutineRunner;
            _draggableLayer = draggableLayer;
            _tableLayer = tableLayer;
            _dragVelocity = dragVelocity;
            _onDroppedOnto = onDroppedOnto;
        }

        public void Begin()
        {
            if (!PointerRaycast.TryHit(out var hit, _draggableLayer)) return;

            var target = hit.collider.gameObject;
            if (IsAttached(target)) return;
            if (!InteractableManager.TryGetInteractable(target, out var interactable)) return;

            //Note: change the layer of the dragged object to prevent the raycasts from hitting it
            _originalLayer = target.layer;
            target.layer = LayerMask.NameToLayer("Ignore Raycast");

            _interactable = interactable;
            _gameObject = target;
            _lastPlace = interactable.GetMainTransform().position;
            _velocity = Vector3.zero;
            _coroutine = _coroutineRunner.StartCoroutine(FollowPointer());
        }

        public void End()
        {
            if (_interactable == null) return;
            if (_coroutine != null) _coroutineRunner.StopCoroutine(_coroutine);
            PutDown();

            GameObject other = null;
            if (PointerRaycast.TryHit(out var hit, _draggableLayer))
            {
                other = hit.collider.gameObject;
                _onDroppedOnto(_interactable, other);
            }

            _interactable.OnDrop(other);
            Release();
        }

        //Note: it could still be on its way, or be carried between two tables
        private void PutDown()
        {
            _interactable.GetMainTransform().position = _lastPlace;
        }

        private void Release()
        {
            _gameObject.layer = _originalLayer;
            _interactable = null;
            _gameObject = null;
            _coroutine = null;
        }

        public static bool IsAttached(GameObject target)
        {
            if (!InstrumentManager.TryGetInstrument(target, out var instrument)) return false;
            return instrument is IHeater heater && heater.IsAttachedToHeatable(out _)
                   || instrument is IHeatable heatable && heatable.IsAttachedToHeater(out _);
        }

        private IEnumerator FollowPointer()
        {
            while (!EventSystem.current.IsPointerOverGameObject(PointerInputModule.kMouseLeftId))
            {
                var target = _interactable.GetMainTransform();
                var isOverSurface = PointerRaycast.TryHit(out var hit, Physics.DefaultRaycastLayers & ~_draggableLayer)
                                    && DropSurface.IsSurface(hit, _tableLayer);
                if (isOverSurface) _lastPlace = hit.point;

                target.position = Vector3.SmoothDamp(target.position, isOverSurface ? hit.point : GetCarryPosition(hit),
                    ref _velocity, 1 / _dragVelocity);
                yield return null;
            }

            //Note: the pointer is over the UI, stop here without dropping onto anything
            PutDown();
            Release();
        }

        private static Vector3 GetCarryPosition(RaycastHit wall)
        {
            var distance = wall.collider == null ? CarryDistance : Mathf.Min(CarryDistance, 0.8f * wall.distance);
            return PointerRaycast.GetRay().GetPoint(distance);
        }
    }
}
