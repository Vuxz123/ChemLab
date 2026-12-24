using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.core.game.hand;
using com.ethnicthv.chemlab.client.game.effect;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.game.device
{
    /// <summary>
    /// Turns around its origin or slides to open: a door, a drawer or a lid. What stands in a drawer moves with it.
    /// </summary>
    public class Door : MovingSurface, IOperable
    {
        [Tooltip("In degrees")]
        [SerializeField] private Vector3 openTurn;
        [SerializeField] private Vector3 openMove;
        [Tooltip("In seconds")]
        [SerializeField] private float duration = 0.45f;
        [Tooltip("Whether the player cannot walk through it while it is closed")]
        [SerializeField] private bool stopsPlayer;

        private Vector3 _closedPosition;
        private Quaternion _closedRotation;
        private float _part;
        private Collider _collider;
        private LayerMask _playerLayer;
        private bool _isPassable;

        public bool IsOpen { get; private set; }
        public override bool IsClosed => !IsOpen && _part <= 0;
        public override bool StopsPlayer => stopsPlayer;
        public bool IsLocked { get; set; }

        private void Awake()
        {
            _closedPosition = transform.localPosition;
            _closedRotation = transform.localRotation;
            _collider = GetComponent<Collider>();
            _playerLayer = LayerMask.GetMask("Ignore Raycast");
        }

        public string GetOperation()
        {
            if (IsLocked) return null;
            return IsOpen ? "Close" : "Open";
        }

        public void Operate()
        {
            if (IsLocked) return;
            IsOpen = !IsOpen;
            LabSound.Play(EffectAssets.Instance.door, transform.position, 0.6f);
        }

        private void Update()
        {
            LetPlayerPass();
            var target = IsOpen ? 1 : 0;
            if (Mathf.Approximately(_part, target)) return;
            _part = Mathf.MoveTowards(_part, target, Time.deltaTime / duration);
            var part = Mathf.SmoothStep(0, 1, _part);
            transform.SetLocalPositionAndRotation(_closedPosition + part * openMove,
                _closedRotation * Quaternion.Euler(part * openTurn));
        }

        //Note: it opens to the player, who would be stuck behind it, and closes while they stand in it
        private void LetPlayerPass()
        {
            if (_collider == null) return;
            var isPassable = !IsClosed || _isPassable && stopsPlayer && IsPlayerInside();
            if (isPassable == _isPassable) return;
            _isPassable = isPassable;
            _collider.excludeLayers = isPassable ? _playerLayer : 0;
        }

        private bool IsPlayerInside()
        {
            var bounds = _collider.bounds;
            return Physics.CheckBox(bounds.center, bounds.extents, Quaternion.identity, _playerLayer);
        }
    }
}
