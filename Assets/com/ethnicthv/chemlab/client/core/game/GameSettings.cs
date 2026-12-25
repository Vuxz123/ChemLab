using UnityEngine;

namespace com.ethnicthv.chemlab.client.core.game
{
    /// <summary>
    /// What the player has chosen in the settings. Kept until the next start, except for the screen, which Unity keeps.
    /// </summary>
    public static class GameSettings
    {
        public const float LeastSensitivity = 0.2f;
        public const float MostSensitivity = 3;

        private const string VolumeKey = "chemlab.volume";
        private const string SensitivityKey = "chemlab.mouse-sensitivity";

        private static float? _sensitivity;

        /// <summary> From 0 to 1 </summary>
        public static float Volume
        {
            get => Read(VolumeKey, 1, 0, 1);
            set
            {
                PlayerPrefs.SetFloat(VolumeKey, Mathf.Clamp01(value));
                Apply();
            }
        }

        /// <summary> How far the head turns, compared to the usual speed </summary>
        public static float MouseSensitivity
        {
            get => _sensitivity ??= Read(SensitivityKey, 1, LeastSensitivity, MostSensitivity);
            set
            {
                _sensitivity = Mathf.Clamp(value, LeastSensitivity, MostSensitivity);
                PlayerPrefs.SetFloat(SensitivityKey, _sensitivity.Value);
            }
        }

        /// <summary> The usual values again. The screen stays as it is </summary>
        public static void Reset()
        {
            PlayerPrefs.DeleteKey(VolumeKey);
            PlayerPrefs.DeleteKey(SensitivityKey);
            _sensitivity = null;
            ViewMotion.IsOn = true;
            Apply();
        }

        /// <summary> Read everything again from what was kept </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void Load()
        {
            _sensitivity = null;
            Apply();
        }

        private static void Apply()
        {
            AudioListener.volume = Volume;
        }

        private static float Read(string key, float usual, float least, float most)
        {
            var value = PlayerPrefs.GetFloat(key, usual);
            return float.IsFinite(value) ? Mathf.Clamp(value, least, most) : usual;
        }
    }
}
