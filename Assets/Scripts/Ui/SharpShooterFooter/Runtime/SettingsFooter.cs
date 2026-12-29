using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SharpShooter.UI
{
    [DisallowMultipleComponent]
    public sealed class SettingsFooter : MonoBehaviour
    {
        [SerializeField] private DisplaySettingsView view;
        [SerializeField] private Slider fov, brightness;
        [SerializeField] private SettingsChoiceRow mode, size;
        [SerializeField] private Button back, defaults, apply;
        [SerializeField] private SettingsPrompt prompt;
        [SerializeField] private TMP_Text status;

        private readonly DisplayModeTrial trial = new DisplayModeTrial();
        private DisplayPreferences baseline, saved, proposed;
        private Button.ButtonClickedEvent originalBack, guardedBack;
        private bool ready, writing, returnAfterKeep, displayVisible;
        private CanvasGroup resetGroup;
        private Selectable previousTab, lastDisplayControl;
        private int lastSecond;
        private double hideAt;
        private SettingsSection[] sections = Array.Empty<SettingsSection>();

        private SettingsSection ActiveSection()
        {
            foreach (var section in sections)
                if (section && section.isActiveAndEnabled) return section;
            return null;
        }

        private bool HasChanges()
        {
            if (!Read().Matches(saved)) return true;
            foreach (var section in sections)
                if (section && section.HasChanges) return true;
            return false;
        }

        private void Start()
        {
            // DisplaySettingsView.Awake has populated the choices before the first Start.
            // Includes inactive pages. Switching tabs never discards the user's draft.
            sections = transform.parent.GetComponentsInChildren<SettingsSection>(true);
            resetGroup = defaults.GetComponent<CanvasGroup>();
            baseline = Read();
            saved = DisplayPreferences.Load(baseline);
            lastDisplayControl = size.GetComponent<Button>();
#if UNITY_WEBGL && !UNITY_EDITOR
            // The browser owns the window. Skip desktop-only rows in a browser build.
            mode.gameObject.SetActive(false);
            size.gameObject.SetActive(false);
            var nav = brightness.navigation;
            nav.selectOnDown = back;
            brightness.navigation = nav;
            lastDisplayControl = brightness;
#endif
            ready = true;
            Connect();
        }

        private void OnEnable()
        {
            if (ready) Connect();
        }

        private void Connect()
        {
            // Preserve the existing Inspector event, including the main-menu focus handoff.
            originalBack = back.onClick;
            guardedBack = new Button.ButtonClickedEvent();
            guardedBack.AddListener(RequestBack);
            back.onClick = guardedBack;
            defaults.onClick.AddListener(RequestDefaults);
            apply.onClick.AddListener(Apply);
            view.Changed += Changed;
            foreach (var section in sections)
            {
                if (!section) continue;
                section.LoadSaved();
                section.Changed += Changed;
            }
            status.text = "";
            Write(saved);
            saved = Read();
            Refresh();
        }

        private void OnDisable()
        {
            trial.Revert();
            if (prompt && prompt.Open) prompt.Hide();
            if (!ready) return;
            view.Changed -= Changed;
            foreach (var section in sections)
                if (section) section.Changed -= Changed;
            if (defaults) defaults.onClick.RemoveListener(RequestDefaults);
            if (apply) apply.onClick.RemoveListener(Apply);
            if (back && back.onClick == guardedBack) back.onClick = originalBack;
        }

        private DisplayPreferences Read()
        {
            Vector2Int pixels = view.ResolutionSize;
            return new DisplayPreferences
            {
                fieldOfView = view.FieldOfView, brightness = view.BrightnessPercent,
                mode = mode.Index, sizeIndex = size.Index, width = pixels.x, height = pixels.y
            };
        }

        private void Write(DisplayPreferences values)
        {
            writing = true;
            try
            {
                // Notify the existing readouts, but suppress intermediate dirty-state changes.
                fov.value = values.fieldOfView;
                brightness.value = values.brightness;
                mode.SetIndexWithoutNotify(values.mode);
                size.SetIndexWithoutNotify(values.sizeIndex);
                var pixels = view.ResolutionSize;
                if (pixels.x != values.width || pixels.y != values.height)
                    size.SetIndexWithoutNotify(baseline.sizeIndex);
            }
            finally { writing = false; }
        }

        private void Changed()
        {
            if (writing) return;
            status.text = "";
            Refresh();
        }

        private void Refresh()
        {
            // Step 3 already keeps Back's down neighbour equal to the selected tab.
            var nav = back.navigation;
            previousTab = nav.selectOnDown;
            bool isDisplay = view.isActiveAndEnabled;
            var active = ActiveSection();
            bool dirty = HasChanges();
            bool canReset = isDisplay || active != null;
            displayVisible = isDisplay;
            defaults.interactable = canReset;
            if (resetGroup) resetGroup.alpha = canReset ? 1f : .42f;
            apply.interactable = dirty;
            var up = isDisplay ? lastDisplayControl : (active ? active.LastControl : previousTab);
            nav.selectOnUp = up;
            nav.selectOnLeft = dirty ? apply : (canReset ? defaults : null);
            nav.selectOnRight = canReset ? defaults : (dirty ? apply : null);
            back.navigation = nav;
            Link(defaults, back, dirty ? apply : back, up, previousTab);
            Link(apply, canReset ? defaults : back, back, up, previousTab);
        }

        private static void Link(Button item, Button left, Button right, Selectable up, Selectable down)
        {
            item.navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit, selectOnLeft = left, selectOnRight = right,
                selectOnUp = up, selectOnDown = down
            };
        }

        private void LateUpdate()
        {
            if (!ready) return;
            if (back.navigation.selectOnDown != previousTab || view.isActiveAndEnabled != displayVisible) Refresh();
            if (trial.Pending)
            {
                int seconds = trial.Remaining;
                if (!prompt.Open) { Revert(); return; }
                if (seconds == 0) { prompt.Cancel(); return; }
                if (seconds != lastSecond)
                {
                    lastSecond = seconds;
                    prompt.SetBody(Countdown(seconds));
                }
            }
            if (!string.IsNullOrEmpty(status.text) && Time.realtimeSinceStartupAsDouble >= hideAt)
                status.text = "";
        }

        private void Notice(string message)
        {
            status.text = message;
            hideAt = Time.realtimeSinceStartupAsDouble + 2.5;
        }

        private void RequestDefaults()
        {
            if (prompt.Open) return;
            var active = ActiveSection();
            if (!view.isActiveAndEnabled && !active) return;
            string page = active ? active.SectionTitle : "Display";
            prompt.Show("Restore " + page + " defaults?", "Only " + page + " will reset. Choose Apply to save the new values.",
                "Cancel", () => defaults.Select(), "Restore", () =>
                {
                    if (active) active.RestoreDefaults();
                    else Write(baseline);
                    Refresh();
                    Notice(apply.interactable ? "Defaults restored. Apply to save." : "Default values restored.");
                    defaults.Select();
                });
        }

        private void RequestBack()
        {
            if (prompt.Open) return;
            if (!HasChanges()) { CloseMenu(); return; }
            prompt.Show("You have unsaved changes", "Save all changes before returning to the main menu?",
                "Keep editing", () => back.Select(), "Apply & return", () => TryApply(true),
                "Discard", () =>
                {
                    Write(saved);
                    foreach (var section in sections)
                        if (section) section.Discard();
                    Refresh();
                    CloseMenu();
                });
        }

        private void CloseMenu()
        {
            originalBack.Invoke();
        }

        private void Apply()
        {
            if (!prompt.Open) TryApply(false);
        }

        private void TryApply(bool close)
        {
            proposed = Read();
            returnAfterKeep = close;
            if (proposed.SameScreen(saved))
            {
                Commit();
                return;
            }
            trial.Begin(proposed);
            lastSecond = trial.Remaining;
            prompt.Show("Keep these display settings?", Countdown(lastSecond),
                "Revert", Revert, "Keep changes", ConfirmScreen);
        }

        private string Countdown(int seconds)
        {
            string choice = DisplaySettingsView.SizeLabel(status.font, new Vector2Int(proposed.width, proposed.height));
            string name = proposed.mode == 0 ? "Fullscreen" : proposed.mode == 1 ? "Borderless" : "Windowed";
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            return $"{name}   {choice}\nReverting in {seconds} seconds.";
#else
            return $"Preview only   {name}   {choice}\nReverting in {seconds} seconds.";
#endif
        }

        private void ConfirmScreen()
        {
            if (!trial.CanKeep(proposed))
            {
                Revert();
                Notice("Display change could not be confirmed.");
                return;
            }
            Commit();
        }

        private void Commit()
        {
            // Defer every write until any display-mode trial is confirmed.
            // DisplayPreferences.Save also flushes the other pending PlayerPrefs keys.
            var before = new Dictionary<string, string>();
            try
            {
                foreach (var section in sections)
                {
                    if (!section || !section.HasChanges) continue;
                    string key = section.PreferenceKey;
                    before.Add(key, PlayerPrefs.HasKey(key) ? PlayerPrefs.GetString(key) : null);
                    PlayerPrefs.SetString(key, section.EncodeDraft());
                }
                if (!proposed.Matches(saved)) proposed.Save();
                else PlayerPrefs.Save();
            }
            catch (Exception error)
            {
                trial.Revert();
                foreach (var item in before)
                {
                    if (item.Value == null) PlayerPrefs.DeleteKey(item.Key);
                    else PlayerPrefs.SetString(item.Key, item.Value);
                }
                Debug.LogWarning("Could not save settings. " + error.Message, this);
                Notice("Save failed. Please try again.");
                Refresh();
                back.Select();
                return;
            }
            trial.Keep();
            saved = proposed;
            foreach (var section in sections)
                if (section) section.Accept();
            Refresh();
            if (returnAfterKeep) CloseMenu();
            else { Notice("Settings saved"); back.Select(); }
        }

        private void Revert()
        {
            trial.Revert();
            // Only the screen trial is cancelled. Leave other edits pending for the player.
            var current = Read();
            current.CopyScreen(saved);
            Write(current);
            Refresh();
            Notice("Previous display mode restored");
            back.Select();
        }

#if UNITY_EDITOR
        public void Configure(DisplaySettingsView display, Slider field, Slider light,
            SettingsChoiceRow modeRow, SettingsChoiceRow sizeRow, Button backButton,
            Button reset, Button save, SettingsPrompt dialog, TMP_Text feedback)
        {
            view = display;
            fov = field;
            brightness = light;
            mode = modeRow;
            size = sizeRow;
            back = backButton;
            defaults = reset;
            apply = save;
            prompt = dialog;
            status = feedback;
        }
#endif
    }
}
