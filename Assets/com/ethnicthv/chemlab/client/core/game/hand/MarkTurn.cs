using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.game;
using com.ethnicthv.chemlab.client.game.tool;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.core.game.hand
{
    /// <summary>
    /// Turns a vessel on its place, until the player sees its marks.
    /// </summary>
    public class MarkTurn
    {
        // In seconds, for half a turn
        private const float LongestDuration = 0.7f;
        private const float ShortestDuration = 0.25f;

        // In degrees, nobody would touch it for less
        private const float SmallestTurn = 1;

        private Transform _tool;
        private Quaternion _start;
        private Quaternion _end;
        private float _duration;
        private float _seconds;

        public bool IsTurning => _tool != null;

        /// <returns> False for a vessel that is a part of a stand </returns>
        public static bool CanTurn(Vessel vessel)
        {
            return vessel.TryGetComponent<PouringTool>(out _) && vessel.TryGetComponent<IInteractable>(out _);
        }

        /// <param name="vessel"> One with marks </param>
        /// <param name="front"> Where the marks will be </param>
        /// <returns> Whether it has to be turned </returns>
        public bool Begin(Vessel vessel, Vector3 front)
        {
            _tool = null;
            var angle = Vector3.SignedAngle(Vector3.ProjectOnPlane(vessel.Marks.forward, Vector3.up), front, Vector3.up);
            if (!CanTurn(vessel) || Mathf.Abs(angle) < SmallestTurn) return false;
            _tool = vessel.GetComponent<IInteractable>().GetMainTransform();
            _start = _tool.rotation;
            _end = Quaternion.AngleAxis(angle, Vector3.up) * _start;
            _duration = Mathf.Lerp(ShortestDuration, LongestDuration, Mathf.Abs(angle) / 180);
            _seconds = 0;
            return true;
        }

        public void Update(float seconds)
        {
            if (_tool == null) return;
            _seconds += seconds;
            _tool.rotation = Quaternion.Slerp(_start, _end, Mathf.SmoothStep(0, 1, _seconds / _duration));
            if (_seconds >= _duration) _tool = null;
        }

        public void Stop() => _tool = null;
    }
}
