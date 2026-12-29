using System;
using SharpShooter.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace SharpShooter.UI
{
    [DisallowMultipleComponent]
    public sealed class KeyBindingDialog : MonoBehaviour
    {
        [SerializeField] private SettingsPrompt prompt;
        [SerializeField] private Button[] rows;
        [SerializeField] private TMP_Text[] values;
        [SerializeField] private TMP_Text hint;
        [SerializeField] private Button restore, done;
        [SerializeField] private GameObject captureShield;
        [SerializeField] private CanvasGroup controls;

        private const string Help = "Choose an action. Use Apply in Settings to save.";
        private MouseBindingLayout layout;
        private string[] keys;
        private Button opener;
        private Action changed;
        private int waiting = -1, began, focus, promptClosed = -1;
        private double deadline;

        private void Awake()
        {
            for (int i = 0; i < rows.Length; ++i)
            {
                int slot = i;
                rows[i].onClick.AddListener(() => Begin(slot));
            }
            restore.onClick.AddListener(ResetKeys);
            done.onClick.AddListener(Finish);
        }

        public void Show(MouseBindingLayout bindings, string[] draft, Button source, Action onEdit)
        {
            layout = bindings;
            keys = draft;
            opener = source;
            changed = onEdit;
            transform.SetAsLastSibling();
            gameObject.SetActive(true);
            focus = 0;
            StopWaiting();
            Refresh();
            rows[0].Select();
        }

        public void Hide()
        {
            if (!gameObject.activeSelf) return;
            waiting = -1;
            gameObject.SetActive(false);
            changed = null;
            keys = null;
            opener = null;
        }

        private void Finish()
        {
            if (prompt.Open || waiting >= 0) return;
            var source = opener;
            Hide();
            if (source && source.isActiveAndEnabled) source.Select();
        }

        private void ResetKeys()
        {
            if (prompt.Open || waiting >= 0) return;
            prompt.Show("Restore key bindings?", "Mouse sensitivity and Invert Y will stay as they are.",
                "Cancel", () => ReturnFromPrompt(restore), "Restore", () =>
                {
                    Array.Copy(layout.OriginalPaths(), keys, keys.Length);
                    Refresh();
                    changed?.Invoke();
                    ReturnFromPrompt(restore);
                });
        }

        private void ReturnFromPrompt(Button target)
        {
            // The UI module may have consumed Escape to dismiss the prompt earlier this frame.
            promptClosed = Time.frameCount;
            target.Select();
        }

        private void Refresh()
        {
            hint.text = Help;
            for (int i = 0; i < rows.Length; ++i)
                values[i].text = NameOf(keys[i]);
        }

        private static string NameOf(string path)
        {
            switch (MouseBindingLayout.Canonical(path))
            {
                case "<mouse>/leftbutton": return "Mouse 1";
                case "<mouse>/rightbutton": return "Mouse 2";
                case "<mouse>/middlebutton": return "Mouse 3";
                case "<mouse>/backbutton": return "Mouse 4";
                case "<mouse>/forwardbutton": return "Mouse 5";
                case "<keyboard>/leftshift": return "L Shift";
                case "<keyboard>/rightshift": return "R Shift";
                case "<keyboard>/leftctrl": return "L Ctrl";
                case "<keyboard>/rightctrl": return "R Ctrl";
            }
            return InputControlPath.ToHumanReadableString(path,
                InputControlPath.HumanReadableStringOptions.OmitDevice);
        }

        private void Begin(int index)
        {
            if (prompt.Open || waiting >= 0) return;
            focus = waiting = index;
            began = Time.frameCount;
            deadline = Time.realtimeSinceStartupAsDouble + 12;
            hint.text = "Press a key or mouse button. Esc cancels.";
            values[index].text = "Listening...";
            controls.interactable = false;
            captureShield.SetActive(true);
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
        }

        private void StopWaiting()
        {
            waiting = -1;
            captureShield.SetActive(false);
            controls.interactable = true;
        }

        private void OnApplicationFocus(bool active)
        {
            if (!active && waiting >= 0 && isActiveAndEnabled) CancelCapture();
        }

        private void CancelCapture()
        {
            StopWaiting();
            Refresh();
            rows[focus].Select();
        }

        // Only sample during an explicit rebind. Wait until the UI has handled the frame,
        // so the Enter/Space/click that opened a slot cannot also become its new binding.
        private void LateUpdate()
        {
            if (prompt.Open || keys == null || Time.frameCount == promptClosed) return;
            var keyboard = Keyboard.current;
            var pad = Gamepad.current;
            bool cancel = (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) ||
                          (pad != null && pad.buttonEast.wasPressedThisFrame);
            if (waiting < 0)
            {
                if (cancel) { Finish(); return; }
                var system = EventSystem.current;
                var selected = system ? system.currentSelectedGameObject : null;
                if (!selected || !selected.transform.IsChildOf(transform)) rows[focus].Select();
                return;
            }

            if (Time.frameCount == began) return;
            if (cancel || Time.realtimeSinceStartupAsDouble >= deadline)
            {
                CancelCapture();
                return;
            }
            string path = ReadButton(keyboard, Mouse.current);
            if (path == null) return;
            if (!MouseBindingLayout.IsButtonPath(path) || layout.Reserved(path))
            {
                hint.text = "That input is reserved. Choose another or press Esc.";
                return;
            }
            int target = waiting;
            StopWaiting();
            Refresh();
            Bind(target, path);
        }

        private static string ReadButton(Keyboard keyboard, Mouse mouse)
        {
            if (keyboard != null)
                foreach (var key in keyboard.allKeys)
                    if (key.wasPressedThisFrame) return "<Keyboard>/" + key.name;
            if (mouse == null) return null;
            if (mouse.leftButton.wasPressedThisFrame) return "<Mouse>/leftButton";
            if (mouse.rightButton.wasPressedThisFrame) return "<Mouse>/rightButton";
            if (mouse.middleButton.wasPressedThisFrame) return "<Mouse>/middleButton";
            if (mouse.backButton.wasPressedThisFrame) return "<Mouse>/backButton";
            if (mouse.forwardButton.wasPressedThisFrame) return "<Mouse>/forwardButton";
            return null;
        }

        private void Bind(int index, string path)
        {
            string next = MouseBindingLayout.Canonical(path);
            if (next == MouseBindingLayout.Canonical(keys[index])) { rows[index].Select(); return; }
            for (int i = 0; i < keys.Length; ++i)
            {
                if (next != MouseBindingLayout.Canonical(keys[i])) continue;
                int other = i;
                string from = layout.slots[index].label;
                string to = layout.slots[other].label;
                prompt.Show("Swap bindings?",
                    $"{from} will use {NameOf(path)}.\n{to} will use {NameOf(keys[index])}.",
                    "Cancel", () => ReturnFromPrompt(rows[index]), "Swap", () => Commit(index, path, other));
                return;
            }
            Commit(index, path, -1);
        }

        private void Commit(int index, string path, int other)
        {
            if (other >= 0) keys[other] = keys[index];
            keys[index] = path;
            Refresh();
            changed?.Invoke();
            rows[index].Select();
        }

#if UNITY_EDITOR
        public void Configure(SettingsPrompt modal, Button[] actions, TMP_Text[] labels, TMP_Text instructions,
            Button reset, Button close, GameObject shield, CanvasGroup grid)
        {
            prompt = modal;
            rows = actions;
            values = labels;
            hint = instructions;
            restore = reset;
            done = close;
            captureShield = shield;
            controls = grid;
        }
#endif
    }
}
