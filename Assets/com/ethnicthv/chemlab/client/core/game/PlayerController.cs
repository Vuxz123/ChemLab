using System.Linq;
using com.ethnicthv.assets.input;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace com.ethnicthv.chemlab.client.core.game
{
    /// <summary>
    /// Walks through the laboratory, and looks around while the right button is held.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [SerializeField] private Transform eyes;
        [SerializeField] private float speed = 28;
        [SerializeField] private float degreesPerPixel = 0.15f;
        [Tooltip("The player stands still while one of these is open")]
        [SerializeField] private GameObject[] blockingViews;

        private readonly PointerPress _lookPress = new();
        private CharacterController _body;
        private GameInteract _gameInteract;
        private PlayerView _view;

        private void Awake()
        {
            _body = GetComponent<CharacterController>();
            var angles = eyes.eulerAngles;
            _view = new PlayerView(angles.y, Mathf.DeltaAngle(0, angles.x));
            _gameInteract = new GameInteract();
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
            var isBlocked = blockingViews.Any(view => view.activeInHierarchy);
            Look(actions, isBlocked);
            Walk(isBlocked || IsTyping() ? Vector2.zero : actions.Walk.ReadValue<Vector2>());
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

        private void Look(GameInteract.GameEnvironmentActions actions, bool isBlocked)
        {
            if (actions.Options.WasPressedThisFrame() && !isBlocked && !EventSystem.current.IsPointerOverGameObject())
                _lookPress.Begin();
            if (actions.Options.WasReleasedThisFrame() || isBlocked) _lookPress.End();

            var delta = actions.MouseMove.ReadValue<Vector2>();
            _lookPress.Move(delta);
            if (_lookPress.IsDrag) Turn(delta * degreesPerPixel);
        }

        private static bool IsTyping()
        {
            var selected = EventSystem.current.currentSelectedGameObject;
            return selected != null && selected.TryGetComponent<TMP_InputField>(out var field) && field.isFocused;
        }
    }
}
