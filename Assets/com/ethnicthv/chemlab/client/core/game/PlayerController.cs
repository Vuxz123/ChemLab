using System.Linq;
using com.ethnicthv.assets.input;
using com.ethnicthv.chemlab.client.core.game.hand;
using com.ethnicthv.chemlab.client.ui;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace com.ethnicthv.chemlab.client.core.game
{
    /// <summary>
    /// Walks through the laboratory and looks around, while the mouse is not needed as a pointer.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [SerializeField] private Transform eyes;
        [SerializeField] private float speed = 28;
        [SerializeField] private float degreesPerPixel = 0.15f;
        [Tooltip("The mouse is a pointer while one of these is open")]
        [SerializeField] private GameObject[] blockingViews;

        private readonly CursorCapture _cursor = new();
        private CharacterController _body;
        private GameInteract _gameInteract;
        private PlayerView _view;

        /// <summary> Whether the mouse turns the head </summary>
        public bool IsCaptured => _cursor.IsCaptured;

        private void Awake()
        {
            _body = GetComponent<CharacterController>();
            var angles = eyes.eulerAngles;
            _view = new PlayerView(angles.y, Mathf.DeltaAngle(0, angles.x));
            _gameInteract = new GameInteract();
        }

        //Note: the player pushes doors and drawers aside
        private void Start()
        {
            foreach (var part in FindObjectsByType<MovingSurface>(FindObjectsSortMode.None)
                         .SelectMany(surface => surface.GetComponentsInChildren<Collider>()))
                Physics.IgnoreCollision(_body, part);
        }

        private void OnEnable()
        {
            _gameInteract.Enable();
        }

        private void OnDisable()
        {
            _gameInteract.Disable();
        }

        private void OnDestroy()
        {
            _gameInteract.Dispose();
        }

        private void Update()
        {
            var actions = _gameInteract.GameEnvironment;
            var isTyping = IsTyping();
            var isViewOpen = blockingViews.Any(view => view.activeInHierarchy);
            var isBack = actions.Back.WasPressedThisFrame();
            var isToggled = actions.Cursor.WasPressedThisFrame() && !isTyping;
            //Note: with a view open, both keys lead back to the laboratory
            if (isBack || isToggled && isViewOpen)
                isToggled = !UIManager.Instance.TryCloseView() && !isViewOpen && !IsCaptured;
            _cursor.Update(isViewOpen, isToggled);
            Cursor.lockState = IsCaptured ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !IsCaptured;

            if (IsCaptured) Turn(actions.MouseMove.ReadValue<Vector2>() * degreesPerPixel);
            Walk(!IsCaptured || isTyping ? Vector2.zero : actions.Walk.ReadValue<Vector2>());
        }

        /// <summary>
        /// Walk one frame, for an input to the right and forward.
        /// </summary>
        public void Walk(Vector2 input)
        {
            _body.SimpleMove(_view.GetDirection(input) * speed);
        }

        public void Turn(Vector2 angles)
        {
            _view.Turn(angles);
            eyes.rotation = _view.Rotation;
        }

        private static bool IsTyping()
        {
            var selected = EventSystem.current.currentSelectedGameObject;
            return selected != null && selected.TryGetComponent<TMP_InputField>(out var field) && field.isFocused;
        }
    }
}
