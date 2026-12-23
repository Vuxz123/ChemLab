using UnityEngine;

namespace com.ethnicthv.chemlab.client.core.game
{
    /// <summary>
    /// Tells a click from a drag with the same button.
    /// </summary>
    public class PointerPress
    {
        // In pixels. A hand is not still while it clicks.
        private const float DragDistance = 6;

        private float _distance;
        private bool _isPressed;

        public bool IsDrag => _isPressed && _distance > DragDistance;

        public void Begin()
        {
            _isPressed = true;
            _distance = 0;
        }

        public void Move(Vector2 delta)
        {
            if (_isPressed) _distance += delta.magnitude;
        }

        /// <summary>
        /// Release the button.
        /// </summary>
        /// <returns>Whether it was a click</returns>
        public bool End()
        {
            var isClick = _isPressed && !IsDrag;
            _isPressed = false;
            return isClick;
        }
    }
}
