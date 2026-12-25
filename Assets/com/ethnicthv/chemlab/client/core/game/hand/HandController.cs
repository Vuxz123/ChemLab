using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.assets.input;
using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.game;
using com.ethnicthv.chemlab.client.game.device;
using com.ethnicthv.chemlab.client.game.effect;
using com.ethnicthv.chemlab.client.game.find;
using com.ethnicthv.chemlab.client.ui;
using com.ethnicthv.chemlab.client.ui.notebook;
using UnityEngine;
using UnityEngine.InputSystem;

namespace com.ethnicthv.chemlab.client.core.game.hand
{
    /// <summary>
    /// The hand of the player: takes tools and puts them down, uses them on what is in the middle of the view, and
    /// touches switches and doors.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    [DefaultExecutionOrder(10)]
    public class HandController : MonoBehaviour
    {
        // A use ends when the player walks away
        private const float FarthestUse = 1.3f * PointerRaycast.Reach;

        // In seconds
        private const float MessageDuration = 2;

        // How much of a step the tool in the hand makes at once. The rest follows.
        private const float CarriedPart = 0.9f;

        [SerializeField] private LayerMask toolLayers;
        [SerializeField] private LayerMask surfaceLayers;
        [Tooltip("How fast the hand follows the view, per second")]
        [SerializeField] private float speed = 14;

        private PlayerController _player;
        private GameInteract _gameInteract;
        private Transform _eyes;
        private Vector3 _lastEyes;
        private LabFinder _finder;
        private HandHighlights _highlights;
        private readonly PutMotion _putMotion = new();

        private GameObject _used;

        // The vessel whose marks are read
        private Vessel _read;
        private Vector3 _readFront;
        private readonly MarkTurn _markTurn = new();
        private HandPose _pose;
        private float _usedSeconds;
        private string _message;
        private float _messageSeconds;

        public PlayerHand Hand { get; private set; }

        private static HudView Hud => UIManager.Instance.Hud;

        private IHandTool _tool => Hand.IsEmpty ? null : Hand.Held.GetComponentInChildren<IHandTool>();

        private void Awake()
        {
            _player = GetComponent<PlayerController>();
            _finder = GetComponent<LabFinder>();
            _gameInteract = new GameInteract();
            Hand = new PlayerHand(toolLayers, surfaceLayers);
        }

        private void Start()
        {
            _eyes = ClientManager.Instance.mainCamera.transform;
            _lastEyes = _eyes.position;
            _highlights = new HandHighlights();
        }

        private void OnEnable() => _gameInteract.Enable();
        private void OnDisable() => _gameInteract.Disable();

        private void OnDestroy()
        {
            _gameInteract.Dispose();
            _highlights?.Dispose();
        }

        private void Update()
        {
            _messageSeconds -= Time.deltaTime;
            var actions = _gameInteract.GameEnvironment;
            if (!_player.IsCaptured)
            {
                EndUse();
                Read(null);
                CloseOptions(actions);
                if (UIManager.Instance.OptionsPanelController.IsOpen) Hud.Show(null, new[] { new KeyHint("Esc", "Close") }, null);
                else Hud.Hide();
                return;
            }

            if (IsAnyPressed(actions)) FinishPutting();
            var isHit = PointerRaycast.TryHit(out var hit);
            var target = isHit ? hit.collider.gameObject : null;
            if (actions.Interact.WasPressedThisFrame() && _used == null && target != null) TakeOrPut(hit);
            if (actions.Operate.WasPressedThisFrame()) FindOperable(target)?.Operate();
            if (actions.Options.WasPressedThisFrame() && _used == null) OpenOptions(target);

            if (actions.Use.WasPressedThisFrame()) BeginUse(target);
            if (!actions.Use.IsPressed() || _used != null && IsFar(_used)) EndUse();
            KeepUsing();
            if (actions.Level.WasPressedThisFrame()) Read(LevelView.FindMarked(_used != null ? _used : target));
            else Read(actions.Level.IsPressed() ? _read : null);
            ShowHud(target, hit);
        }

        //Note: after the player has moved
        private void LateUpdate()
        {
            PlayLanding(_putMotion.Update(Time.deltaTime));
            if (_player.IsCaptured) ShowHighlights();

            var step = _eyes.position - _lastEyes;
            _lastEyes = _eyes.position;
            if (Hand.IsEmpty) return;
            if (_used == null) Hand.Held.position += CarriedPart * step;
            var bounds = ToolBox.GetBounds(Hand.Held);
            var freeDistance = PointerRaycast.TryHit(out var hit) ? hit.distance : float.PositiveInfinity;
            var goal = _used == null || _pose == HandPose.Rest
                ? HandPlacement.FindRest(_eyes, bounds, freeDistance)
                : HandPlacement.FindUse(_eyes.eulerAngles.y, bounds, _pose, HandPlacement.FindPoint(_used, _pose));
            var part = 1 - Mathf.Exp(-speed * Time.deltaTime);
            Hand.Held.SetPositionAndRotation(Vector3.Lerp(Hand.Held.position, goal.position, part),
                Quaternion.Slerp(Hand.Held.rotation, goal.rotation, part));
        }

        private void ShowHighlights()
        {
            var isHit = PointerRaycast.TryHit(out var hit);
            _highlights.ShowTarget(isHit && _used == null && _read == null ? FindVisibleTarget(hit) : null, Time.deltaTime);
            if (!isHit || _used != null || _read != null || Hand.IsEmpty) return;
            var isFree = Hand.TryFindPlace(hit, _eyes.eulerAngles.y, out var place, out _);
            if (isFree || DropSurface.IsSurface(hit, surfaceLayers)) _highlights.ShowPlace(Hand.Held, place, isFree);
        }

        /// <returns> The tool, door or switch that the player looks at, null for other furniture </returns>
        private Transform FindVisibleTarget(RaycastHit hit)
        {
            var tool = Hand.FindTool(hit);
            if (tool != null) return tool;
            return hit.collider.GetComponentInParent<IOperable>() switch
            {
                Door door when door.GetOperation() != null => door.transform,
                WallClock clock => clock.VisiblePart,
                Control control when control.GetOperation() != null => control.VisiblePart,
                _ => null
            };
        }

        private void TakeOrPut(RaycastHit hit)
        {
            if (!Hand.IsEmpty)
            {
                var tool = Hand.Held;
                var start = new Pose(tool.position, tool.rotation);
                if (Hand.TryPut(hit, _eyes.eulerAngles.y, out var problem)) _putMotion.Begin(tool, start);
                else Say(problem);
                return;
            }

            //Note: with an empty hand, doors and switches can be clicked too
            if (Hand.TryTake(hit)) PlaySound(Hand.Held, 0.3f);
            else FindOperable(hit.collider.gameObject)?.Operate();
        }

        private static bool IsAnyPressed(GameInteract.GameEnvironmentActions actions)
        {
            return actions.Interact.WasPressedThisFrame() || actions.Operate.WasPressedThisFrame() ||
                   actions.Options.WasPressedThisFrame() || actions.Use.WasPressedThisFrame() || actions.Level.WasPressedThisFrame();
        }

        //Note: a fast player already uses the tool that is still on its way
        private void FinishPutting()
        {
            if (!_putMotion.IsMoving) return;
            PlayLanding(_putMotion.Finish());
            Physics.SyncTransforms();
        }

        private static void PlayLanding(Transform tool)
        {
            if (tool != null) PlaySound(tool, 0.7f);
        }

        private static void PlaySound(Transform tool, float volume)
        {
            var isGlass = tool.GetComponentInChildren<Vessel>() != null;
            LabSound.Play(isGlass ? EffectAssets.Instance.glass : EffectAssets.Instance.thud, tool.position, volume);
        }

        private void BeginUse(GameObject target)
        {
            if (target == null || _tool?.GetUse(target, out _pose) == null) return;
            _used = target;
            _usedSeconds = 0;
        }

        private void KeepUsing()
        {
            if (_used == null || _tool == null) return;
            var message = _tool.Use(_used, Time.deltaTime, _usedSeconds);
            _usedSeconds += Time.deltaTime;
            if (message != null) Say(message);
        }

        //Note: the vessel can be gone
        private void Read(Vessel vessel)
        {
            if (vessel == null)
            {
                _markTurn.Stop();
                _read = null;
                _player.Focus = null;
                return;
            }

            if (_read != vessel)
            {
                _readFront = LevelView.FindFront(vessel, _eyes.position);
                if (_markTurn.Begin(vessel, _readFront)) PlaySound(vessel.transform, 0.12f);
            }

            _read = vessel;
            _markTurn.Update(Time.deltaTime);
            _player.Focus = LevelView.Find(vessel, _readFront);
        }

        private void EndUse()
        {
            if (_used == null) return;
            _tool?.EndUse();
            _used = null;
        }

        private bool IsFar(GameObject target)
        {
            return Vector3.Distance(target.GetComponent<Collider>().ClosestPointOnBounds(_eyes.position), _eyes.position) > FarthestUse;
        }

        //Note: the burner in the hand has a valve too
        private IOperable FindOperable(GameObject target)
        {
            var operable = target == null ? null : target.GetComponentInParent<IOperable>();
            //Note: only of a tool, the top of a counter is not one of its doors
            if (operable == null && target != null && Hand.FindTool(target) != null)
                operable = target.GetComponentInChildren<IOperable>();
            if (operable == null && !Hand.IsEmpty) operable = Hand.Held.GetComponentInChildren<IOperable>();
            return operable?.GetOperation() == null ? null : operable;
        }

        private List<(string name, Action onClick)> FindOptions(GameObject target)
        {
            var other = target == null ? null : target.GetComponentInParent<IInteractable>();
            if (Hand.IsEmpty) return other?.GetOptions();
            var held = Hand.Held.GetComponentInChildren<IInteractable>();
            var options = other == null ? null : held.GetDropOptions(((Component)other).gameObject);
            return options is { Count: > 0 } ? options : held.GetOptions();
        }

        private void OpenOptions(GameObject target)
        {
            var options = FindOptions(target);
            if (options == null || options.Count == 0) return;
            var middle = new Vector2(Screen.width, Screen.height) / 2;
            UIManager.Instance.OptionsPanelController.SetupOptions(options, middle);
            UIManager.Instance.OptionsPanelController.OpenPanel();
        }

        private static void CloseOptions(GameInteract.GameEnvironmentActions actions)
        {
            var panel = UIManager.Instance.OptionsPanelController;
            if (!panel.IsOpen) return;
            var isOutside = actions.Interact.WasPressedThisFrame() && !panel.Contains(Mouse.current.position.ReadValue());
            if (isOutside || actions.Use.WasPressedThisFrame() || actions.Options.WasPressedThisFrame()) panel.ClosePanel();
        }

        private void Say(string text)
        {
            _message = text;
            _messageSeconds = MessageDuration;
        }

        private void ShowHud(GameObject target, RaycastHit hit)
        {
            var hints = new List<KeyHint>();
            if (_used == null)
            {
                var tool = target == null ? null : Hand.FindTool(hit);
                if (Hand.IsEmpty && tool != null) hints.Add(new KeyHint("Left", "Take"));
                if (Hand.FindSlot(hit) != null) hints.Add(new KeyHint("Left", "Put on it"));
                else if (!Hand.IsEmpty && DropSurface.IsSurface(hit, surfaceLayers)) hints.Add(new KeyHint("Left", "Put down"));
                if (target != null && _tool?.GetUse(target, out _) is { } use) hints.Add(new KeyHint("Hold right", use));
                if (FindOperable(target)?.GetOperation() is { } operation) hints.Add(new KeyHint("E", operation));
                if (FindOptions(target)?.Any() == true) hints.Add(new KeyHint("F", "More"));
            }

            if (_read == null && LevelView.FindMarked(_used != null ? _used : target) != null) hints.Add(new KeyHint("Hold C", "Look at its level"));
            if (_finder != null && (_finder.IsTracking || hints.Count == 0 && Hand.IsEmpty))
                hints.Add(new KeyHint("Q", _finder.IsTracking ? "Stop finding" : "Find"));
            Hud.Point(target != null && _used == null && FindVisibleTarget(hit) != null);
            //Note: a name would cover the marks
            if (_read != null) target = null;
            Hud.Show(target == null ? null : ToolDescription.Get(target), hints, _messageSeconds > 0 ? _message : ToolDescription.DescribeHeld(Hand.Held),
                target == null ? null : ToolDescription.GetLabels(target));
        }
    }
}
