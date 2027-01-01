using UnityEngine;

namespace SharpShooter.UI
{
    // Only a standalone Windows player can change the real screen. Editor tests are simulated.
    internal sealed class DisplayModeTrial
    {
        private const double Duration = 15.0;
        private double deadline;
        public bool Pending { get; private set; }
        public int Remaining => Mathf.Max(0, Mathf.CeilToInt((float)(deadline - Time.realtimeSinceStartupAsDouble)));
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        private Vector2Int original;
        private FullScreenMode previousMode;
        private int startFrame;
#endif

        public void Begin(DisplayPreferences proposed)
        {
            deadline = Time.realtimeSinceStartupAsDouble + Duration;
            Pending = true;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            original = new Vector2Int(Screen.width, Screen.height);
            previousMode = Screen.fullScreenMode;
            startFrame = Time.frameCount;
            Screen.SetResolution(proposed.width, proposed.height, proposed.ScreenMode);
#endif
        }

        public bool CanKeep(DisplayPreferences proposed)
        {
            if (!Pending || Remaining == 0) return false;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            // A driver may substitute another size. Never store an unverified mode.
            return Time.frameCount > startFrame && Screen.width == proposed.width &&
                Screen.height == proposed.height && Screen.fullScreenMode == proposed.ScreenMode;
#else
            return true;
#endif
        }

        public void Keep() => Pending = false;

        public void Revert()
        {
            if (!Pending) return;
            Pending = false;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            Screen.SetResolution(original.x, original.y, previousMode);
#endif
        }
    }
}
