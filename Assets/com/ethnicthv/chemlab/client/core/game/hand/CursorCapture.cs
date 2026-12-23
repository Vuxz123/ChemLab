namespace com.ethnicthv.chemlab.client.core.game.hand
{
    /// <summary>
    /// Whether the mouse turns the head or moves the pointer. Views need the pointer, and the player can ask for it.
    /// </summary>
    public class CursorCapture
    {
        private bool _isViewOpen = true;

        public bool IsCaptured { get; private set; }

        /// <param name="isViewOpen"> Whether a view is open that needs the pointer </param>
        /// <param name="isToggled"> Whether the player asked to change it in this frame </param>
        public void Update(bool isViewOpen, bool isToggled)
        {
            if (isViewOpen != _isViewOpen) IsCaptured = !isViewOpen;
            else if (isToggled) IsCaptured = !IsCaptured;
            _isViewOpen = isViewOpen;
        }
    }
}
