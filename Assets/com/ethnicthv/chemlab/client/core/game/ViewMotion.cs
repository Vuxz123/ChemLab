using UnityEngine;

namespace com.ethnicthv.chemlab.client.core.game
{
    /// <summary>
    /// Whether the view moves with the steps of the player. Some people feel sick from it, so it can be turned off.
    /// </summary>
    public static class ViewMotion
    {
        private const string Key = "chemlab.view-motion";

        private static bool? _isOn;

        public static bool IsOn
        {
            get => _isOn ??= PlayerPrefs.GetInt(Key, 1) != 0;
            set
            {
                _isOn = value;
                PlayerPrefs.SetInt(Key, value ? 1 : 0);
            }
        }
    }
}
