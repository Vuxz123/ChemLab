using UnityEngine;

namespace com.ethnicthv.chemlab.client.core.game
{
    /// <summary>
    /// Stops everything in the laboratory. The chemistry counts the time of the game, so it stops too.
    /// </summary>
    public static class GamePause
    {
        public static bool IsPaused { get; private set; }

        public static void Set(bool isPaused)
        {
            IsPaused = isPaused;
            Time.timeScale = isPaused ? 0 : 1;
            AudioListener.pause = isPaused;
        }

        //Note: these values stay when a scene is loaded again
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Reset() => Set(false);
    }
}
