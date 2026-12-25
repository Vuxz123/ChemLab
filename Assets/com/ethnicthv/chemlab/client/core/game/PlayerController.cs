using System.Linq;
using com.ethnicthv.assets.input;
using com.ethnicthv.chemlab.client.core.game.hand;
using com.ethnicthv.chemlab.client.game.effect;
using com.ethnicthv.chemlab.client.ui;
using UnityEngine;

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

        private const float StepVolume = 0.22f;

        // To bend down to something, in seconds
        private const float FocusDuration = 0.25f;

        private readonly CursorCapture _cursor = new();
        private readonly Gait _gait = new();
        private CharacterController _body;
        private GameInteract _gameInteract;
        private PlayerView _view;
        private Vector3 _eyePlace;
        private Pose _focus;
        private float _focusPart;

        /// <summary> Where the eyes are instead of above the feet. The player stands still meanwhile </summary>
        public Pose? Focus { get; set; }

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
            var ui = UIManager.Instance;
            if (actions.Back.WasPressedThisFrame()) ui.GoBack();
            //Note: in a view, the same key leads from one field to the next
            _cursor.Update(ui.IsViewOpen, !ui.IsViewOpen && actions.Cursor.WasPressedThisFrame());
            if (IsCaptured) ui.ReleaseKeys();
            Cursor.lockState = IsCaptured ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !IsCaptured;

            if (IsCaptured && Focus == null) Turn(actions.MouseMove.ReadValue<Vector2>() * (degreesPerPixel * GameSettings.MouseSensitivity));
            var input = !IsCaptured || Focus != null ? Vector2.zero : actions.Walk.ReadValue<Vector2>();
            Walk(input, actions.Run.IsPressed());
            Bend(Time.deltaTime);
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

        /// <summary>
        /// Bring the eyes nearer to the focus, or back. After the player has walked.
        /// </summary>
        public void Bend(float seconds)
        {
            if (Focus is { } focus) _focus = focus;
            var wasBent = _focusPart > 0;
            _focusPart = Mathf.MoveTowards(_focusPart, Focus == null ? 0 : 1, seconds / FocusDuration);
            if (_focusPart <= 0 && !wasBent) return;
            var part = Mathf.SmoothStep(0, 1, _focusPart);
            eyes.SetPositionAndRotation(Vector3.Lerp(eyes.position, _focus.position, part),
                Quaternion.Slerp(_view.Rotation, _focus.rotation, part));
        }

        public void Turn(Vector2 angles)
        {
            _view.Turn(angles);
            eyes.rotation = _view.Rotation;
        }
    }
}
