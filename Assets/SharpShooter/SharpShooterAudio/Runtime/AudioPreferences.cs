using System;
using UnityEngine;

namespace SharpShooter.Gameplay
{
    [Serializable]
    public struct AudioPreferences
    {
        public int master, music, effects;
        public bool muted;
        [SerializeField] private int version;

#if UNITY_EDITOR
        public const string Key = "SharpShooter.Audio.Editor.v1";
#else
        public const string Key = "SharpShooter.Audio.Player.v1";
#endif
        public static AudioPreferences Defaults => new AudioPreferences
        {
            version = 1, master = 80, music = 45, effects = 85, muted = false
        };

        private float MasterGain => muted ? 0f : Mathf.Clamp01(master / 100f);
        public float MusicGain => MasterGain * Mathf.Clamp01(music / 100f);
        public float EffectsGain => MasterGain * Mathf.Clamp01(effects / 100f);

        public bool Matches(AudioPreferences other) =>
            master == other.master && music == other.music && effects == other.effects && muted == other.muted;

        private static bool Valid(int n) => n >= 0 && n <= 100;

        public static AudioPreferences Load()
        {
            if (!PlayerPrefs.HasKey(Key)) return Defaults;
            try
            {
                var value = JsonUtility.FromJson<AudioPreferences>(PlayerPrefs.GetString(Key));
                if (value.version == 1 && Valid(value.master) && Valid(value.music) && Valid(value.effects))
                    return value;
            }
            catch (ArgumentException) { }
            Debug.LogWarning("Could not read saved audio levels. Using the default mix.");
            return Defaults;
        }
    }
}
