using System.Linq;
using com.ethnicthv.assets.input;
using com.ethnicthv.chemlab.client.core.game.hand;
using com.ethnicthv.chemlab.client.game.effect;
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
        [Tooltip("How much faster the player runs than walks")]
        [SerializeField] private float runFactor = 1.6f;
        [SerializeField] private float degreesPerPixel = 0.15f;
        [Tooltip("The mouse is a pointer while one of these is open")]
        [SerializeField] private GameObject[] blockingViews;

        private const float StepVolume = 0.22f;

        private readonly CursorCapture _cursor = new();
        private readonly Gait _gait = new();
        private CharacterController _body;
        private GameInteract _gameInteract;
        private PlayerView _view;
        private Vector3 _eyePlace;

        /// <summary> Whether the mouse turns the head </summary>
        public bool IsCaptured => _cursor.IsCaptured;

        private void Awake()
        {
            _body = GetComponent<CharacterController>();
            _eyePlace = eyes.localPosition;
            var angles = eyes.eulerAngles;
            _view = new PlayerView(angles.y, Mathf.DeltaAngle(0, angles.x));
            _gameInteract = new GameInteract();
        }

        //Note: the player pushes the doors of cabinets and drawers aside
        private void Start()
        {
            foreach (var part in FindObjectsByType<MovingSurface>(FindObjectsSortMode.None).Where(surface => !surface.StopsPlayer)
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

            if (IsCaptured) Turn(actions.MouseMove.ReadValue<Vector2>() * (degreesPerPixel * GameSettings.MouseSensitivity));
            var input = !IsCaptured || isTyping ? Vector2.zero : actions.Walk.ReadValue<Vector2>();
            Walk(input, actions.Run.IsPressed());
        }

        /// <summary>
        /// Walk one frame, for an input to the right and forward.
        /// </summary>
        public void Walk(Vector2 input, bool isRunning = false)
        {
            var goal = _view.GetDirection(input) * (isRunning ? runFactor * speed : speed);
            _body.SimpleMove(_gait.Accelerate(goal, Time.deltaTime));

            var velocity = _body.velocity;
            if (_gait.Move(new Vector2(velocity.x, velocity.z).magnitude, Time.deltaTime))
                LabSound.Play(EffectAssets.Instance.step, transform.position, StepVolume);
            var bob = ViewMotion.IsOn ? _gait.Bob : Vector2.zero;
            eyes.localPosition = _eyePlace + Quaternion.Euler(0, _view.Yaw, 0) * bob;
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
