using UnityEngine;

namespace com.ethnicthv.chemlab.client.core.game.hand
{
    /// <summary>
    /// Moves a tool from the hand to the place where it was put. Only what the player sees takes time: the tool belongs
    /// to its place from the start.
    /// </summary>
    public class PutMotion
    {
        // In seconds
        public const float Duration = 0.16f;

        private Transform _tool;
        private Transform _parent;
        private Pose _start;
        private Pose _end;
        private float _seconds;

        public bool IsMoving => _tool != null;

        /// <param name="tool"> It is already at its place </param>
        /// <param name="start"> Where it was in the hand </param>
        public void Begin(Transform tool, Pose start)
        {
            Finish();
            _tool = tool;
            _parent = tool.parent;
            _start = start;
            _end = new Pose(tool.localPosition, tool.localRotation);
            _seconds = 0;
            tool.SetPositionAndRotation(start.position, start.rotation);
        }

        /// <returns> The tool that arrived just now, null if there is none </returns>
        public Transform Update(float seconds)
        {
            if (!IsMoving) return null;
            //Note: something else moved it away
            if (_tool.parent != _parent)
            {
                _tool = null;
                return null;
            }

            _seconds += seconds;
            var rest = 1 - Mathf.Clamp01(_seconds / Duration);
            if (rest <= 0) return Finish();

            var part = 1 - rest * rest * rest;
            var (position, rotation) = (_end.position, _end.rotation);
            if (_parent != null) (position, rotation) = (_parent.TransformPoint(position), _parent.rotation * rotation);
            _tool.SetPositionAndRotation(Vector3.Lerp(_start.position, position, part),
                Quaternion.Slerp(_start.rotation, rotation, part));
            return null;
        }

        /// <summary>
        /// Put the tool at its place now.
        /// </summary>
        public Transform Finish()
        {
            var tool = _tool;
            _tool = null;
            if (tool != null && tool.parent == _parent) tool.SetLocalPositionAndRotation(_end.position, _end.rotation);
            return tool;
        }
    }
}
