using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;

namespace com.ethnicthv.chemlab.client.ui.notebook
{
    /// <summary>
    /// The open screens, the uppermost last.
    /// </summary>
    public class ScreenStack
    {
        private readonly List<IScreen> _screens = new();

        public bool IsViewOpen => _screens.Count > 0;

        public IScreen Top => _screens.LastOrDefault();

        /// <summary>
        /// Open a screen, or bring it to the front if it is open.
        /// </summary>
        public void Open(IScreen screen)
        {
            _screens.Remove(screen);
            _screens.Add(screen);
            screen.Root.style.display = DisplayStyle.Flex;
            screen.Root.BringToFront();
            screen.OnShown();
        }

        /// <summary>
        /// Close the uppermost screen, unless it has to be answered.
        /// </summary>
        /// <returns> false if none is open </returns>
        public bool TryCloseTop()
        {
            if (!IsViewOpen) return false;
            if (Top.CanBeLeft) Close(Top);
            return true;
        }

        public void Close(IScreen screen)
        {
            var wasTop = Top == screen;
            if (!_screens.Remove(screen)) return;
            Hide(screen);
            if (wasTop) Top?.OnShown();
        }

        public void CloseAll()
        {
            var screens = _screens.ToList();
            _screens.Clear();
            for (var i = screens.Count - 1; i >= 0; i--) Hide(screens[i]);
        }

        private static void Hide(IScreen screen)
        {
            screen.Root.style.display = DisplayStyle.None;
            screen.OnHidden();
        }
    }
}
