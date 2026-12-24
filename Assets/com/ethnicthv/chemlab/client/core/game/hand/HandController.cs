using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.assets.input;
using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.game;
using com.ethnicthv.chemlab.client.game.effect;
using com.ethnicthv.chemlab.client.ui;
using com.ethnicthv.chemlab.client.ui.hand;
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

        [SerializeField] private HandHud hud;
        [SerializeField] private LayerMask toolLayers;
        [SerializeField] private LayerMask surfaceLayers;
        [Tooltip("How fast the hand follows the view, per second")]
        [SerializeField] private float speed = 14;

        private PlayerController _player;
        private GameInteract _gameInteract;
        private Transform _eyes;

        private GameObject _used;
        private HandPose _pose;
        private float _usedSeconds;
        private string _message;
        private float _messageSeconds;

        public PlayerHand Hand { get; private set; }

        private IHandTool _tool => Hand.IsEmpty ? null : Hand.Held.GetComponentInChildren<IHandTool>();

        private void Awake()
        {
            _player = GetComponent<PlayerController>();
            _gameInteract = new GameInteract();
            Hand = new PlayerHand(toolLayers, surfaceLayers);
        }

        private void Start()
        {
            _eyes = ClientManager.Instance.mainCamera.transform;
        }

        private void OnEnable() => _gameInteract.Enable();
        private void OnDisable() => _gameInteract.Disable();
        private void OnDestroy() => _gameInteract.Dispose();

        private void Update()
        {
            _messageSeconds -= Time.deltaTime;
            var actions = _gameInteract.GameEnvironment;
            if (!_player.IsCaptured)
            {
                EndUse();
                CloseOptions(actions);
                if (UIManager.Instance.OptionsPanelController.IsOpen) hud.Show(null, new[] { HandHud.Hint("Esc", "Close") }, null);
                else hud.Hide();
                return;
            }

            var isHit = PointerRaycast.TryHit(out var hit);
            var target = isHit ? hit.collider.gameObject : null;
            if (actions.Interact.WasPressedThisFrame() && _used == null && target != null) TakeOrPut(hit);
            if (actions.Operate.WasPressedThisFrame()) FindOperable(target)?.Operate();
            if (actions.Options.WasPressedThisFrame() && _used == null) OpenOptions(target);

            if (actions.Use.WasPressedThisFrame()) BeginUse(target);
            if (!actions.Use.IsPressed() || _used != null && IsFar(_used)) EndUse();
            KeepUsing();
            ShowHud(target, hit);
        }

        //Note: after the player has moved
        private void LateUpdate()
        {
            if (Hand.IsEmpty) return;
            var bounds = ToolBox.GetBounds(Hand.Held);
            var freeDistance = PointerRaycast.TryHit(out var hit) ? hit.distance : float.PositiveInfinity;
            var goal = _used == null
                ? HandPlacement.FindRest(_eyes, bounds, freeDistance)
                : HandPlacement.FindUse(_eyes.eulerAngles.y, bounds, _pose, HandPlacement.FindPoint(_used, _pose));
            var part = 1 - Mathf.Exp(-speed * Time.deltaTime);
            Hand.Held.SetPositionAndRotation(Vector3.Lerp(Hand.Held.position, goal.position, part),
                Quaternion.Slerp(Hand.Held.rotation, goal.rotation, part));
        }

        private void TakeOrPut(RaycastHit hit)
        {
            if (!Hand.IsEmpty)
            {
                var tool = Hand.Held;
                if (Hand.TryPut(hit, _eyes.eulerAngles.y, out var problem)) PlaySound(tool, 0.7f);
                else Say(problem);
                return;
            }

            //Note: with an empty hand, doors and switches can be clicked too
            if (Hand.TryTake(hit)) PlaySound(Hand.Held, 0.3f);
            else FindOperable(hit.collider.gameObject)?.Operate();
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
            var hints = new List<string>();
            if (_used == null)
            {
                var tool = target == null ? null : Hand.FindTool(hit);
                if (Hand.IsEmpty && tool != null) hints.Add(HandHud.Hint("Left", "Take"));
                if (Hand.FindSlot(hit) != null) hints.Add(HandHud.Hint("Left", "Put on it"));
                else if (!Hand.IsEmpty && DropSurface.IsSurface(hit, surfaceLayers)) hints.Add(HandHud.Hint("Left", "Put down"));
                if (target != null && _tool?.GetUse(target, out _) is { } use) hints.Add(HandHud.Hint("Hold right", use));
                if (FindOperable(target)?.GetOperation() is { } operation) hints.Add(HandHud.Hint("E", operation));
                if (FindOptions(target)?.Any() == true) hints.Add(HandHud.Hint("F", "More"));
            }

            hud.Show(target == null ? null : ToolDescription.Get(target), hints, _messageSeconds > 0 ? _message : null);
        }
    }
}
