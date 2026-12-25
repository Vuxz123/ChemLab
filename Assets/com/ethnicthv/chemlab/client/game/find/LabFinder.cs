using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.assets.input;
using com.ethnicthv.chemlab.client.core.game;
using com.ethnicthv.chemlab.client.core.game.hand;
using com.ethnicthv.chemlab.client.game.effect;
using com.ethnicthv.chemlab.client.ui;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.game.find
{
    /// <summary>
    /// Lets a thing of the laboratory glow through walls and doors, until the player has it.
    /// </summary>
    [RequireComponent(typeof(PlayerController), typeof(HandController))]
    [DefaultExecutionOrder(20)]
    public class LabFinder : MonoBehaviour
    {
        private const int FoundBit = 128;

        // Something that cannot be taken is found from here, in meters
        private const float NearDistance = 1.6f;

        // The outline grows and shrinks slowly, without flashing
        private const float PulsesPerSecond = 0.8f;
        private const float SmallestWidth = 3;
        private const float LargestWidth = 6;
        private const float SmallestFill = 0.15f;
        private const float LargestFill = 0.4f;
        private static readonly Color FoundColor = new(0.3f, 0.95f, 1, 0.95f);

        private PlayerController _player;
        private HandController _hand;
        private GameInteract _gameInteract;
        private Highlight _highlight;
        private FoundItem _item;
        private Vector3 _top;

        public bool IsTracking => _item != null;
        public FoundItem Item => _item;

        private void Awake()
        {
            _player = GetComponent<PlayerController>();
            _hand = GetComponent<HandController>();
            _gameInteract = new GameInteract();
            _highlight = new Highlight(FoundBit, true);
        }

        private void OnEnable() => _gameInteract.Enable();
        private void OnDisable() => _gameInteract.Disable();

        private void OnDestroy()
        {
            _gameInteract.Dispose();
            _highlight.Dispose();
        }

        public List<FoundItem> GetItems()
        {
            return FoundItem.FindAll(transform.position, _hand.Hand.Held);
        }

        public void Track(FoundItem item)
        {
            _item = item;
            var shapes = item.Place.GetComponentsInChildren<MeshRenderer>()
                .Where(renderer => Highlight.IsShape(renderer, out _)).Select(renderer => renderer.bounds).ToList();
            var bounds = shapes.Count == 0 ? new Bounds(item.Place.position, Vector3.zero) : shapes[0];
            foreach (var shape in shapes) bounds.Encapsulate(shape);
            _top = item.Place.InverseTransformPoint(new Vector3(bounds.center.x, bounds.max.y, bounds.center.z));
        }

        public void Stop()
        {
            _item = null;
        }

        private void Update()
        {
            if (!_player.IsCaptured || !_gameInteract.GameEnvironment.Find.WasPressedThisFrame()) return;
            if (IsTracking) Stop();
            else UIManager.Instance.Utility.FindPanelController.OpenPanel(this);
        }

        //Note: after the player has moved
        private void LateUpdate()
        {
            //Note: it may have been deleted
            if (IsTracking && _item.Place == null) Stop();
            if (IsTracking && IsFound())
            {
                LabSound.Play(EffectAssets.Instance.chime, transform.position, 0.5f);
                Stop();
            }

            var isShown = IsTracking && _player.IsCaptured;
            if (!isShown)
            {
                UIManager.Instance.Marker.Hide();
                return;
            }

            var part = 0.5f - 0.5f * Mathf.Cos(2 * Mathf.PI * PulsesPerSecond * Time.time);
            _highlight.SetStyle(FoundColor, Mathf.Lerp(SmallestWidth, LargestWidth, part), Mathf.Lerp(SmallestFill, LargestFill, part));
            _highlight.Draw(_item.Place);
            UIManager.Instance.Marker.Show(FindOnScreen(ClientManager.Instance.mainCamera, _item.Place.TransformPoint(_top)), _item.Name, GetDistance());
        }

        /// <returns> From 0 to 1 on the whole screen. The camera leaves out its edges when it is very wide or high </returns>
        public static Vector3 FindOnScreen(Camera view, Vector3 point)
        {
            var place = view.WorldToViewportPoint(point);
            var part = view.rect;
            return new Vector3(part.x + place.x * part.width, part.y + place.y * part.height, place.z);
        }

        private bool IsFound()
        {
            if (_item.CanBeTaken) return _hand.Hand.Held == _item.Place;
            return GetDistance() < NearDistance;
        }

        private float GetDistance() => FoundItem.GetDistance(_item.Place, transform.position);
    }
}
