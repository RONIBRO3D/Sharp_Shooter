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
    public sealed class ControllerMappingDialog : MonoBehaviour
    {
        [SerializeField] private SettingsPrompt prompt;
        [SerializeField] private GameObject overview, picker;
        [SerializeField] private TMP_Text title, hint;
        [SerializeField] private Button[] actions, options;
        [SerializeField] private TMP_Text[] values, owners;
        [SerializeField] private Button reset, done, back;

        private ControllerLayout layout;
        private int[] buttons;
        private Button opener;
        private Action changed;
        private int slot = -1, lastTransition = -1;
        private Button fallback;

        private void Awake()
        {
            for (int i = 0; i < actions.Length; i++)
            {
                int index = i;
                actions[i].onClick.AddListener(() => Pick(index));
            }
            for (int i = 0; i < options.Length; i++)
            {
                int index = i;
                options[i].onClick.AddListener(() => Choose(index));
            }
            reset.onClick.AddListener(Restore);
            done.onClick.AddListener(Finish);
            back.onClick.AddListener(ReturnToActions);
        }

        public void Show(ControllerLayout model, int[] draft, Button source, Action onEdit)
        {
            layout = model;
            buttons = draft;
            opener = source;
            changed = onEdit;
            slot = -1;
            transform.SetAsLastSibling();
            gameObject.SetActive(true);
            ReturnToActions();
        }

        public void Hide()
        {
            if (!gameObject.activeSelf) return;
            gameObject.SetActive(false);
            changed = null;
            buttons = null;
            opener = fallback = null;
        }

        private void Focus(Button target)
        {
            lastTransition = Time.frameCount;
            fallback = target;
            target.Select();
        }

        private void Finish()
        {
            if (prompt.Open) return;
            var source = opener;
            Hide();
            if (source && source.isActiveAndEnabled) source.Select();
        }

        private void ReturnToActions()
        {
            int previous = slot;
            slot = -1;
            overview.SetActive(true);
            picker.SetActive(false);
            title.text = "Button mapping";
            hint.text = "Choose an action. Use Apply in Settings to save.";
            for (int i = 0; i < values.Length; i++)
                values[i].text = ControllerLayout.Labels[buttons[i]];
            Focus(actions[Mathf.Max(0, previous)]);
        }

        private void Pick(int index)
        {
            if (prompt.Open) return;
            slot = index;
            overview.SetActive(false);
            picker.SetActive(true);
            title.text = "Assign " + ControllerLayout.Actions[index];
            hint.text = "Choose a button. You can swap two assignments.";
            for (int i = 0; i < owners.Length; i++)
            {
                int owner = Array.IndexOf(buttons, i);
                owners[i].text = layout.reserved[i] ? "Reserved" :
                    owner < 0 ? "Free" : ControllerLayout.Actions[owner];
                owners[i].color = owner < 0 ? new Color32(160, 186, 211, 255) : new Color32(92, 235, 255, 255);
            }
            Focus(options[buttons[index]]);
        }

        private void Choose(int button)
        {
            if (prompt.Open || slot < 0) return;
            if (layout.reserved[button])
            {
                hint.text = "Another gameplay action needs that button. Choose a different one.";
                return;
            }
            int other = Array.IndexOf(buttons, button);
            if (other == slot) { ReturnToActions(); return; }
            if (other < 0) { Assign(button, -1); return; }

            string first = ControllerLayout.Actions[slot] + " will use " + ControllerLayout.Labels[button] + ".";
            string second = ControllerLayout.Actions[other] + " will use " + ControllerLayout.Labels[buttons[slot]] + ".";
            prompt.Show("Swap buttons?", first + "\n" + second,
                "Cancel", () => Focus(options[button]), "Swap", () => Assign(button, other));
        }

        private void Assign(int button, int other)
        {
            if (other >= 0) buttons[other] = buttons[slot];
            buttons[slot] = button;
            changed?.Invoke();
            ReturnToActions();
        }

        private void Restore()
        {
            if (prompt.Open) return;
            prompt.Show("Restore button mapping?", "Only the four controller buttons will reset.",
                "Cancel", () => Focus(reset), "Restore", () =>
                {
                    Array.Copy(layout.defaults, buttons, buttons.Length);
                    changed?.Invoke();
                    ReturnToActions();
                    Focus(reset);
                });
        }

        private void LateUpdate()
        {
            if (buttons == null || prompt.Open || lastTransition == Time.frameCount) return;
            var keyboard = Keyboard.current;
            var pad = Gamepad.current;
            if ((keyboard != null && keyboard.escapeKey.wasPressedThisFrame) ||
                (pad != null && pad.buttonEast.wasPressedThisFrame))
            {
                if (slot >= 0) ReturnToActions();
                else Finish();
                return;
            }
            var system = EventSystem.current;
            var current = system ? system.currentSelectedGameObject : null;
            var page = slot < 0 ? overview : picker;
            if (!current || !current.transform.IsChildOf(page.transform)) fallback.Select();
        }

#if UNITY_EDITOR
        public void Configure(SettingsPrompt modal, GameObject main, GameObject choices, TMP_Text heading,
            TMP_Text instructions, Button[] rows, TMP_Text[] labels, Button[] picks, TMP_Text[] names,
            Button restore, Button close, Button cancel)
        {
            prompt = modal;
            overview = main;
            picker = choices;
            title = heading;
            hint = instructions;
            actions = rows;
            values = labels;
            options = picks;
            owners = names;
            reset = restore;
            done = close;
            back = cancel;
        }
#endif
    }
}
