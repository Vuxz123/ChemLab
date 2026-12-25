using UnityEngine.UIElements;

namespace com.ethnicthv.chemlab.client.ui.notebook
{
    /// <summary>
    /// A page, window or dialog that the player can open and close.
    /// </summary>
    public interface IScreen
    {
        public VisualElement Root { get; }

        /// <summary> Whether the escape key closes it </summary>
        public bool CanBeLeft => true;

        /// <summary> It is now the uppermost one: opened, or no longer covered by another </summary>
        public void OnShown();

        /// <summary> It was closed. Not called when another one covers it </summary>
        public void OnHidden();
    }
}
