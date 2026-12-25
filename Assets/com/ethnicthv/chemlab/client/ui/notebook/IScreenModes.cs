using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.ui.notebook
{
    /// <summary>
    /// The sizes that the game can have on the monitor.
    /// </summary>
    public interface IScreenModes
    {
        bool IsFullScreen { get; }
        Vector2Int Size { get; }
        IReadOnlyList<Vector2Int> Sizes { get; }
        void Use(Vector2Int size, bool isFullScreen);
    }

    public class MonitorModes : IScreenModes
    {
        public bool IsFullScreen => Screen.fullScreen;
        public Vector2Int Size => new(Screen.width, Screen.height);

        //Note: each size is there once for every refresh rate
        public IReadOnlyList<Vector2Int> Sizes =>
            Screen.resolutions.Select(mode => new Vector2Int(mode.width, mode.height)).Distinct().ToList();

        public void Use(Vector2Int size, bool isFullScreen)
        {
            Screen.SetResolution(size.x, size.y, isFullScreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
        }
    }
}
