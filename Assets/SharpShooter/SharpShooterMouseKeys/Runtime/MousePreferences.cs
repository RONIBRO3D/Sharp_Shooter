using System;
using UnityEngine;

namespace SharpShooter.Gameplay
{
    [Serializable]
    public sealed class MousePreferences
    {
        public const string Key = "SharpShooter.MouseKeys.v1";
        public int sensitivity = 100, aim = 75;
        public bool inverted;
        public string[] paths;
        public string[] bindingIds;

        public static MousePreferences Defaults(MouseBindingLayout layout)
        {
            var ids = new string[layout.slots.Length];
            for (int i = 0; i < ids.Length; ++i) ids[i] = layout.slots[i].bindingId;
            return new MousePreferences { paths = layout.OriginalPaths(), bindingIds = ids };
        }

        public static MousePreferences Load(MouseBindingLayout layout)
        {
            var result = Defaults(layout);
            if (!PlayerPrefs.HasKey(Key)) return result;
            try
            {
                var data = JsonUtility.FromJson<MousePreferences>(PlayerPrefs.GetString(Key));
                if (data == null) return result;
                if (data.sensitivity >= 10 && data.sensitivity <= 300 && data.sensitivity % 5 == 0)
                    result.sensitivity = data.sensitivity;
                if (data.aim >= 10 && data.aim <= 150 && data.aim % 5 == 0)
                    result.aim = data.aim;
                result.inverted = data.inverted;
                if (data.bindingIds == null || data.bindingIds.Length != result.bindingIds.Length ||
                    !layout.Valid(data.paths)) return result;
                for (int i = 0; i < data.bindingIds.Length; ++i)
                    if (data.bindingIds[i] != result.bindingIds[i]) return result;
                result.paths = data.paths;
            }
            catch (ArgumentException)
            {
                Debug.LogWarning("Could not read Mouse & Keys settings. Using defaults.");
            }
            return result;
        }

        public bool Matches(int normal, int aimed, bool flip, string[] keys)
        {
            if (sensitivity != normal || aim != aimed || inverted != flip ||
                keys == null || paths.Length != keys.Length) return false;
            for (int i = 0; i < keys.Length; ++i)
                if (MouseBindingLayout.Canonical(paths[i]) != MouseBindingLayout.Canonical(keys[i])) return false;
            return true;
        }

        public Vector2 Scale(Vector2 raw, bool zoomed)
        {
            float gain = sensitivity * .01f;
            if (zoomed) gain *= aim * .01f;
            return new Vector2(raw.x * gain, raw.y * (inverted ? -gain : gain));
        }
    }
}
