using System;
using System.Collections.Generic;
using System.Diagnostics;
using com.ethnicthv.assets.input;
using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.ui;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace com.ethnicthv.chemlab.client.core.game
{
    [RequireComponent(typeof(ClientManager))]
    public class GameRaycastManager : MonoBehaviour
    {
        public static GameRaycastManager Instance { get; private set; }

        [SerializeField] private float hoverMinimumTime = 0.5f;
        [SerializeField] private int skipFixedFrames = 5;
        [SerializeField] private float dragVelocity = 10;
        [SerializeField] private LayerMask draggableLayer;
        [SerializeField] private LayerMask tableLayer;
        
        public event Action<RaycastHit> OnRaycastHit = delegate { };

        private GameInteract _gameInteract;
        private DragHandler _dragHandler;
        private readonly PointerPress _rightPress = new();

        private bool _isLeftPointerOverGameObject;
        private bool _isRightPointerOverGameObject;

#if UNITY_EDITOR
        private readonly Queue<Vector3> _debugRaycastHits = new();
#endif

        private int _skipFrames;
        private GameObject _hitGameObject;
        private float _hoverInterval;

        private void Awake()
        {
            Instance = this;

            _dragHandler = new DragHandler(this, draggableLayer, tableLayer, dragVelocity, OpenDropOptionsPanel);
            _gameInteract = new GameInteract();

            _gameInteract.GameEnvironment.Interact.performed += _ => OnLeftClick();
            _gameInteract.GameEnvironment.Options.performed += _ => _rightPress.Begin();
            _gameInteract.GameEnvironment.Options.canceled += _ => OnRightRelease();
            _gameInteract.GameEnvironment.Hold.performed += _ => OnDragStart();
            _gameInteract.GameEnvironment.Hold.canceled += _ => _dragHandler.End();
            _gameInteract.GameEnvironment.MouseMove.performed += context => OnMouseMove(context.ReadValue<Vector2>());

            _gameInteract.Enable();
        }

        private void Start()
        {
            _skipFrames = skipFixedFrames;
        }

        private void Update()
        {
            var mouse = Mouse.current;
            if (mouse == null) return;

            if (mouse.leftButton.wasPressedThisFrame)
            {
                _isLeftPointerOverGameObject = EventSystem.current.IsPointerOverGameObject(PointerInputModule.kMouseLeftId);
            }

            if (mouse.rightButton.wasPressedThisFrame)
            {
                _isRightPointerOverGameObject = EventSystem.current.IsPointerOverGameObject(PointerInputModule.kMouseRightId);
            }
        }

        private void FixedUpdate()
        {
            if (_skipFrames > 0)
            {
                _skipFrames--;
                return;
            }

            _skipFrames = skipFixedFrames;

            if (EventSystem.current.IsPointerOverGameObject(PointerInputModule.kMouseLeftId)) return;
            if (!PointerRaycast.TryHit(out var hit)) return;

            OnRaycastHit.Invoke(hit);
            
            if (_hitGameObject != hit.collider.gameObject)
            {
                _hitGameObject = hit.collider.gameObject;
                _hoverInterval = 0;
            }
            else
            {
                _hoverInterval += Time.fixedDeltaTime;
            }
            
            if (_hoverInterval < hoverMinimumTime) return;
            
            if (!InteractableManager.TryGetInteractable(hit.collider.gameObject, out var interactable)) return;
            
            //Note: Hover Event
            interactable.OnHover();
            
            //Note: Open Hover Panel
            var hover = interactable.GetHoverPanel();
            if (hover.panelObject == null) return;
            var panel = UIManager.Instance.OpenHoverPanel(hover.panelObject);
            hover.setupFunction?.Invoke(panel);
        }

        private void OnMouseMove(Vector2 delta)
        {
            _rightPress.Move(delta);
            UIManager.Instance.CloseHoverPanel();
        }

        private void OnLeftClick()
        {
            //Note: Close the options panel if it is open
            UIManager.Instance.OptionsPanelController.ClosePanel();
            
            if (_isLeftPointerOverGameObject) return;

            if (!PointerRaycast.TryHit(out var hit)) return;

            if (InteractableManager.TryGetInteractable(hit.collider.gameObject, out var interactable))
            {
                interactable.OnInteract();
            }

            RecordDebugHit(hit.point);
        }

        private void OnRightRelease()
        {
            //Note: with the button held, the player looks around
            if (_rightPress.End()) OnRightClick();
        }

        private void OnRightClick()
        {
            if (_isRightPointerOverGameObject) return;

            if (!PointerRaycast.TryHit(out var hit)) return;

            if (InteractableManager.TryGetInteractable(hit.collider.gameObject, out var interactable))
            {
                OpenOptionsPanel(interactable);
            }

            RecordDebugHit(hit.point);
        }

        private static void OpenOptionsPanel(IInteractable interactable)
        {
            var options = interactable.GetOptions();
            if (options == null || options.Count == 0) return;
            OpenOptionsPanel(options);
        }

        private static void OpenDropOptionsPanel(IInteractable interactable, GameObject other)
        {
            var options = interactable.GetDropOptions(other);
            if (options == null) return;
            OpenOptionsPanel(options);
        }

        private static void OpenOptionsPanel(IReadOnlyList<(string, Action)> options)
        {
            UIManager.Instance.OptionsPanelController.SetupOptions(options, Input.mousePosition);
            UIManager.Instance.OptionsPanelController.OpenPanel();
        }

        private void OnDragStart()
        {
            if (_isLeftPointerOverGameObject) return;
            _dragHandler.Begin();
        }

        [Conditional("UNITY_EDITOR")]
        private void RecordDebugHit(Vector3 point)
        {
#if UNITY_EDITOR
            _debugRaycastHits.Enqueue(point);
            if (_debugRaycastHits.Count > 5) _debugRaycastHits.Dequeue();
#endif
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            if (!Application.isPlaying) return;
            if (_debugRaycastHits.Count < 2) return;
            foreach (var hit in _debugRaycastHits)
            {
                Gizmos.color = Color.red;
                Gizmos.DrawSphere(hit, 0.1f);
            }
        }
#endif
    }
}