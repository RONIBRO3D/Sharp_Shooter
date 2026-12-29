using System;
using UnityEngine;

namespace SharpShooter.UI
{
    // One verified, committed snapshot. Menu drafts are never written by slider callbacks.
    [Serializable]
    public struct DisplayPreferences
    {
        public int fieldOfView;
        public int brightness;
        public int mode;
        public int width;
        public int height;
        public int sizeIndex;
        // Indices follow the menu order, not the numeric order of Unity enums.
        public FullScreenMode ScreenMode => mode == 0 ? FullScreenMode.ExclusiveFullScreen :
            mode == 1 ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;

#if UNITY_EDITOR
        private const string Key = "SharpShooter.Display.Editor.v1";
#else
        private const string Key = "SharpShooter.Display.Player.v1";
#endif
        public bool SameScreen(DisplayPreferences other)
        {
            return mode == other.mode && width == other.width && height == other.height;
        }

        public bool Matches(DisplayPreferences other)
        {
            return fieldOfView == other.fieldOfView && brightness == other.brightness && SameScreen(other);
        }

        internal void CopyScreen(DisplayPreferences source)
        {
            mode = source.mode;
            width = source.width;
            height = source.height;
            sizeIndex = source.sizeIndex;
        }

        // Use the live device as the starting point in a build, including after monitor changes.
        // The Editor deliberately remembers its simulated screen choices between Play sessions.
        public static DisplayPreferences Load(DisplayPreferences fallback)
        {
            if (!PlayerPrefs.HasKey(Key)) return fallback;
            try
            {
                var saved = JsonUtility.FromJson<DisplayPreferences>(PlayerPrefs.GetString(Key));
                if (saved.fieldOfView < 30 || saved.fieldOfView > 90 ||
                    saved.brightness < 50 || saved.brightness > 150)
                    return fallback;
                fallback.fieldOfView = saved.fieldOfView;
                fallback.brightness = saved.brightness;
#if UNITY_EDITOR
                if (saved.mode >= 0 && saved.mode < 3 && saved.sizeIndex >= 0 &&
                    saved.sizeIndex < 5 && saved.width > 0 && saved.height > 0)
                    fallback.CopyScreen(saved);
#endif
            }
            catch (ArgumentException)
            {
                Debug.LogWarning("Display preferences could not be read. Using the current defaults.");
            }
            return fallback;
        }

        internal void Save()
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(this));
            PlayerPrefs.Save();
        }
    }
}
