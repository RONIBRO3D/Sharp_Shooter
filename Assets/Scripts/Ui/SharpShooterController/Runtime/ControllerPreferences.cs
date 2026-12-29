using System;
using UnityEngine;

namespace SharpShooter.Gameplay
{
    [Serializable]
    public sealed class ControllerPreferences
    {
        public const string Key = "SharpShooter.Controller.v1";
        public int horizontal = 65, vertical = 50, deadZone = 12;
        public bool invertY;
        // The four entries are always Jump, Sprint, Fire and Zoom, in that order.
        public int[] buttons;

        public static ControllerPreferences Defaults(ControllerLayout layout) =>
            new ControllerPreferences { buttons = (int[])layout.defaults.Clone() };

        public static ControllerPreferences Load(ControllerLayout layout)
        {
            var result = Defaults(layout);
            if (!PlayerPrefs.HasKey(Key)) return result;
            try
            {
                var data = JsonUtility.FromJson<ControllerPreferences>(PlayerPrefs.GetString(Key));
                if (data == null) return result;
                if (data.horizontal >= 1 && data.horizontal <= 100) result.horizontal = data.horizontal;
                if (data.vertical >= 1 && data.vertical <= 100) result.vertical = data.vertical;
                if (data.deadZone >= 0 && data.deadZone <= 40) result.deadZone = data.deadZone;
                result.invertY = data.invertY;
                if (layout.Valid(data.buttons)) result.buttons = data.buttons;
            }
            catch (ArgumentException)
            {
                Debug.LogWarning("Could not read the controller settings. Using defaults.");
            }
            return result;
        }

        public bool Matches(int x, int y, int dead, bool invert, int[] mapping)
        {
            if (horizontal != x || vertical != y || deadZone != dead || invertY != invert ||
                mapping == null || buttons.Length != mapping.Length) return false;
            for (int i = 0; i < buttons.Length; ++i)
                if (buttons[i] != mapping[i]) return false;
            return true;
        }

        // Raw right stick -> radial dead zone -> degrees per second at RotationSpeed = 1.
        // The original controller supplies delta time, zoom speed and pitch limits.
        public Vector2 Look(Vector2 raw)
        {
            float radius = raw.magnitude;
            float inner = deadZone * .01f;
            if (radius <= inner) return Vector2.zero;
            float strength = (Mathf.Min(radius, 1f) - inner) / (1f - inner);
            float scale = 3.6f * strength / radius;
            return new Vector2(raw.x * horizontal, raw.y * (invertY ? vertical : -vertical)) * scale;
        }
    }
}
