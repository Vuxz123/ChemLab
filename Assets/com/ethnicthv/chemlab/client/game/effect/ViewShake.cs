using System.Collections.Generic;
using com.ethnicthv.chemlab.client.core.game;
using UnityEngine;
using UnityEngine.Rendering;

namespace com.ethnicthv.chemlab.client.game.effect
{
    /// <summary>
    /// Shakes the picture after an explosion. Nothing else sees that, so the player still points at the
    /// same thing.
    /// </summary>
    public class ViewShake : MonoBehaviour
    {
        // For a second
        private const float Decay = 1.5f;

        // Fifteen units are one meter
        private const float MostOffset = 0.3f;
        private const float FarDistance = 70;

        // In degrees
        private const float MostRoll = 2;

        private float _trauma;
        private float _time;
        private bool _isMoved;
        private Vector3 _place;
        private Quaternion _rotation;

        /// <param name="strength"> 1 for the strongest, right in front of the player </param>
        public static void Add(Vector3 place, float strength)
        {
            //Note: not from the ClientManager, as the one of a scene that is loaded again is destroyed
            var camera = Camera.main;
            //Note: some people feel sick from it
            if (camera == null || !ViewMotion.IsOn) return;
            if (!camera.TryGetComponent<ViewShake>(out var shake)) shake = camera.gameObject.AddComponent<ViewShake>();
            shake._trauma = Mathf.Clamp01(shake._trauma + GetTrauma(Vector3.Distance(camera.transform.position, place), strength));
        }

        public static float GetTrauma(float distance, float strength) => strength * Mathf.Clamp01(1 - distance / FarDistance);

        private void Update()
        {
            _trauma = Mathf.Max(0, _trauma - Decay * Time.unscaledDeltaTime);
            _time += Time.unscaledDeltaTime * 30;
        }

        //Note: only the picture moves. Between two pictures, the view is where the player has turned it
        private void OnEnable()
        {
            RenderPipelineManager.beginContextRendering += Move;
            RenderPipelineManager.endContextRendering += MoveBack;
        }

        private void OnDisable()
        {
            RenderPipelineManager.beginContextRendering -= Move;
            RenderPipelineManager.endContextRendering -= MoveBack;
        }

        private void MoveBack(ScriptableRenderContext context, List<Camera> cameras)
        {
            if (!_isMoved) return;
            transform.localPosition = _place;
            transform.localRotation = _rotation;
            _isMoved = false;
        }

        private void Move(ScriptableRenderContext context, List<Camera> cameras)
        {
            if (_trauma <= 0 || _isMoved) return;
            (_place, _rotation, _isMoved) = (transform.localPosition, transform.localRotation, true);
            var shake = _trauma * _trauma;
            transform.position += MostOffset * shake *
                                  (transform.right * Mathf.Sin(1.7f * _time) + transform.up * Mathf.Sin(2.3f * _time));
            transform.rotation *= Quaternion.Euler(0, 0, MostRoll * shake * Mathf.Sin(1.1f * _time));
        }
    }
}
