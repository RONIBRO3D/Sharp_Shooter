using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SharpShooter.UI
{
    // Staged values only. No camera, monitor, exposure or preference writes here.
    [DisallowMultipleComponent]
    public sealed class DisplaySettingsView : MonoBehaviour
    {
        [SerializeField] private Slider fieldOfView;
        [SerializeField] private TMP_Text fovValue;
        [SerializeField] private Slider brightness;
        [SerializeField] private TMP_Text brightnessValue;
        [SerializeField] private SettingsChoiceRow mode;
        [SerializeField] private SettingsChoiceRow resolution;

        private static readonly FullScreenMode[] Modes =
        {
            FullScreenMode.ExclusiveFullScreen, FullScreenMode.FullScreenWindow, FullScreenMode.Windowed
        };
        private static readonly string[] ModeNames = { "Fullscreen", "Borderless", "Windowed" };

        private readonly List<Vector2Int> sizes = new List<Vector2Int>();
        public int FieldOfView => Mathf.RoundToInt(fieldOfView.value);
        public int BrightnessPercent => Mathf.RoundToInt(brightness.value);
        public FullScreenMode DisplayMode => Modes[mode.Index];
        public Vector2Int ResolutionSize => sizes.Count > 0 ? sizes[resolution.Index] : Vector2Int.zero;
        public event Action Changed;

        // Some static TMP atlases only include ASCII.
        private string DegreeSuffix => fovValue.font.HasCharacter('\u00B0') ? "\u00B0" : " deg";
        public static string SizeLabel(TMP_FontAsset font, Vector2Int size)
        {
            string separator = font.HasCharacter('\u00D7') ? " \u00D7 " : " x ";
            return size.x + separator + size.y;
        }

        private void Awake()
        {
            // Initialize once so switching tabs leaves the draft intact.
            var initialSize = new Vector2Int(1920, 1080);
            var initialMode = FullScreenMode.ExclusiveFullScreen;

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            initialSize = new Vector2Int(Screen.width, Screen.height);
            initialMode = Screen.fullScreenMode;
            foreach (var entry in Screen.resolutions)
            {
                var size = new Vector2Int(entry.width, entry.height);
                if (size.x > 0 && size.y > 0 && !sizes.Contains(size)) sizes.Add(size);
            }
            if (!sizes.Contains(initialSize)) sizes.Add(initialSize);
            sizes.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
#else
            // Reference choices for the Editor UI test. These never change the OS display.
            sizes.Add(new Vector2Int(1280, 720));
            sizes.Add(new Vector2Int(1600, 900));
            sizes.Add(initialSize);
            sizes.Add(new Vector2Int(2560, 1440));
            sizes.Add(new Vector2Int(3840, 2160));
#endif
            var labels = new string[sizes.Count];
            for (int i = 0; i < labels.Length; i++)
                labels[i] = SizeLabel(fovValue.font, sizes[i]);

            mode.SetChoices(ModeNames, Array.IndexOf(Modes, initialMode));
            resolution.SetChoices(labels, sizes.IndexOf(initialSize));
        }

        private void OnEnable()
        {
            Refresh();
            fieldOfView.onValueChanged.AddListener(SliderChanged);
            brightness.onValueChanged.AddListener(SliderChanged);
            mode.Changed += Notify;
            resolution.Changed += Notify;
        }

        private void OnDisable()
        {
            fieldOfView.onValueChanged.RemoveListener(SliderChanged);
            brightness.onValueChanged.RemoveListener(SliderChanged);
            mode.Changed -= Notify;
            resolution.Changed -= Notify;
        }

        private void SliderChanged(float unused)
        {
            Refresh();
            Notify();
        }

        private void Notify() => Changed?.Invoke();

        private void Refresh()
        {
            fovValue.text = FieldOfView + DegreeSuffix;
            brightnessValue.text = BrightnessPercent + "%";
        }

#if UNITY_EDITOR
        public void Configure(Slider fov, TMP_Text fovLabel, Slider brightnessSlider,
            TMP_Text brightnessLabel, SettingsChoiceRow modeRow, SettingsChoiceRow resolutionRow)
        {
            fieldOfView = fov;
            fovValue = fovLabel;
            brightness = brightnessSlider;
            brightnessValue = brightnessLabel;
            mode = modeRow;
            resolution = resolutionRow;
            Refresh();
        }
#endif
    }
}
