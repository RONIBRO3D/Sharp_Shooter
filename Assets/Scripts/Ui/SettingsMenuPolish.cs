using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

namespace SharpShooter.UI
{
    // Read shortcuts before the EventSystem handles Cancel. Dispatch after the UI
    // update so closing a dialog cannot also close Settings on the same press.
    [DefaultExecutionOrder(-5000), DisallowMultipleComponent]
    public sealed class SettingsMenuPolish : MonoBehaviour
    {
        [SerializeField] private Button[] tabs;
        [SerializeField] private Button back, apply;
        [SerializeField] private SettingsPrompt prompt;
        [SerializeField] private KeyBindingDialog keys;
        [SerializeField] private ControllerMappingDialog mapping;
        [SerializeField] private TMP_Text feedback, pending;

        private Selectable lastSelection;
        private int firstFrame, requestFrame = -1, direction;
        private bool requestBack, ready;

        private bool DialogOpen => prompt.Open || keys.isActiveAndEnabled || mapping.isActiveAndEnabled;

        private void OnEnable()
        {
            firstFrame = Time.frameCount;
            ready = back && apply && feedback && pending && prompt && keys && mapping &&
                    tabs != null && tabs.Length == 4 && tabs[0] && tabs[1] && tabs[2] && tabs[3];
            if (!ready)
                Debug.LogWarning("Select Settings Panel and run step 13 to connect the settings shortcuts.", this);
        }

        private void OnDisable()
        {
            requestFrame = -1;
            lastSelection = null;
            if (pending) pending.gameObject.SetActive(false);
        }

        private void Update()
        {
            requestFrame = -1;
            if (!ready || Time.frameCount == firstFrame || DialogOpen || !Application.isFocused) return;

            var keyboard = Keyboard.current;
            var pad = Gamepad.current;
            requestBack = (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) ||
                          (pad != null && pad.buttonEast.wasPressedThisFrame);
            direction = 0;
            if (keyboard != null && keyboard.tabKey.wasPressedThisFrame &&
                !keyboard.altKey.isPressed && !keyboard.ctrlKey.isPressed)
                direction = keyboard.shiftKey.isPressed ? -1 : 1;
            else if (pad != null)
            {
                bool left = pad.leftShoulder.wasPressedThisFrame;
                bool right = pad.rightShoulder.wasPressedThisFrame;
                if (left != right) direction = left ? -1 : 1;
            }
            if (requestBack || direction != 0) requestFrame = Time.frameCount;
        }

        private void LateUpdate()
        {
            if (!ready) return;
            bool blocked = DialogOpen;
            // Apply already reflects changes across all pages. Keep existing timed
            // messages (saved, reverted, reset, etc.) in charge of this space.
            bool show = !blocked && apply.IsInteractable() && string.IsNullOrEmpty(feedback.text);
            if (pending.gameObject.activeSelf != show) pending.gameObject.SetActive(show);
            if (blocked || Time.frameCount == firstFrame) return;

            var system = EventSystem.current;
            if (!system || system.alreadySelecting) return;
            if (requestFrame == Time.frameCount)
            {
                if (requestBack)
                {
                    // Use the footer's normal unsaved-changes guard, never hide the panel directly.
                    if (Usable(back)) back.onClick.Invoke();
                    return;
                }
                int current = Array.IndexOf(tabs, back.navigation.selectOnDown as Button);
                if (current >= 0)
                {
                    var next = tabs[(current + direction + tabs.Length) % tabs.Length];
                    // SettingsTabButton.OnSelect is the existing tab switch handler.
                    if (Usable(next)) next.Select();
                }
            }

            // Restore navigation after a click on empty background. Never take
            // focus from a dialog, a rebind operation or an unrelated UI.
            var selected = system.currentSelectedGameObject;
            if (selected && !selected.transform.IsChildOf(transform)) return;
            var control = selected ? selected.GetComponent<Selectable>() : null;
            if (Usable(control))
            {
                lastSelection = control;
                return;
            }
            var fallback = Usable(lastSelection) ? lastSelection : back.navigation.selectOnDown;
            if (Usable(fallback)) fallback.Select();
        }

        private static bool Usable(Selectable control) =>
            control && control.isActiveAndEnabled && control.IsInteractable();

#if UNITY_EDITOR
        private const string Operation = "Review and Polish Settings";
        private const string HintName = "Unsaved Changes";
        private static readonly string[] Names = { "Display", "Audio", "Mouse & Keys", "Controller" };
        private static readonly int[] Counts = { 4, 4, 4, 5 };

        [MenuItem("Tools/Sharp Shooter/13 - Review and Polish Settings")]
        private static void Review()
        {
            try
            {
                var panel = Selection.activeTransform as RectTransform;
                if (EditorApplication.isPlayingOrWillChangePlaymode || !panel ||
                    panel.name != "Settings Panel" || !panel.gameObject.scene.IsValid() ||
                    !panel.gameObject.scene.isLoaded || PrefabStageUtility.GetCurrentPrefabStage() != null)
                    throw new InvalidOperationException("Exit Play Mode. Select Settings Panel in the MainMenu Hierarchy.");

                var canvas = panel.GetComponentInParent<Canvas>(true);
                if (!canvas) throw new InvalidOperationException("Settings Panel needs its parent Canvas.");
                var footer = Need<SettingsFooter>(panel, "Settings Footer");
                var backButton = Need<Button>(panel, "Back Button");
                var saveButton = Need<Button>(footer.transform, "Apply Button");
                var reset = Need<Button>(footer.transform, "Defaults Button");
                var status = Need<TMP_Text>(footer.transform, "Status");
                var modal = Need<SettingsPrompt>(canvas.transform, "Settings Prompt");
                var keyboardDialog = Need<KeyBindingDialog>(canvas.transform, "Key Binding Dialog");
                var gamepadDialog = Need<ControllerMappingDialog>(canvas.transform, "Controller Mapping Dialog");

                var group = panel.GetComponent<SettingsTabGroup>();
                if (!group || !group.enabled)
                    throw new InvalidOperationException("Check Settings Tab Group on Settings Panel.");
                CheckLink(group, "backButton", backButton);
                CheckLink(footer, "back", backButton);
                CheckLink(footer, "apply", saveButton);
                CheckLink(footer, "defaults", reset);
                CheckLink(footer, "prompt", modal);
                CheckLink(footer, "status", status);
                CheckLink(keyboardDialog, "prompt", modal);
                CheckLink(gamepadDialog, "prompt", modal);
                var buttons = new Button[Names.Length];
                for (int i = 0; i < buttons.Length; i++)
                    buttons[i] = Need<Button>(panel, "Settings Tabs/" + Names[i] + " Tab");

                // All checks happen before any component or child is created.
                for (int i = 0; i < buttons.Length; i++)
                {
                    var page = Need<RectTransform>(panel, "Settings Pages/" + Names[i] + " Page");
                    var tab = buttons[i];
                    var action = tab.GetComponent<SettingsTabButton>();
                    if (!action || !action.enabled || action.Control != tab)
                        throw new InvalidOperationException("Check the tab component on " + tab.name + ".");
                    CheckLink(group, "tabs.Array.data[" + i + "]", action);
                    CheckLink(action, "group", group);
                    CheckLink(action, "page", page.gameObject);
                    if (tab.navigation.selectOnLeft != buttons[(i + 3) % 4] ||
                        tab.navigation.selectOnRight != buttons[(i + 1) % 4])
                        throw new InvalidOperationException("Check left and right navigation on " + tab.name + ".");
                    CheckRows(tab, page, backButton, Counts[i]);
                }

                var display = Need<DisplaySettingsView>(panel, "Settings Pages/Display Page/Display Controls");
                var audio = Need<AudioSettingsView>(panel, "Settings Pages/Audio Page/Audio Controls");
                var mouse = Need<MouseSettingsView>(panel, "Settings Pages/Mouse & Keys Page/Mouse Controls");
                var pad = Need<ControllerSettingsView>(panel, "Settings Pages/Controller Page/Controller Controls");
                if (!footer.enabled || !display.enabled || !audio.enabled || !mouse.enabled || !pad.enabled)
                    throw new InvalidOperationException("Enable the footer and all four settings view scripts.");
                CheckLink(footer, "view", display);
                CheckLink(mouse, "dialog", keyboardDialog);
                CheckLink(pad, "dialog", gamepadDialog);
                if (panel.GetComponentsInChildren<SettingsSection>(true).Length != 3)
                    throw new InvalidOperationException("Expected one Audio, Mouse & Keys and Controller section.");

                Attach(panel, buttons, backButton, saveButton, modal, keyboardDialog, gamepadDialog, status);
                Debug.Log("Settings review passed. Four tabs, 17 rows, footer and dialog links checked. Save MainMenu.", panel);
            }
            catch (Exception error)
            {
                EditorUtility.DisplayDialog("Sharp Shooter", error.Message, "OK");
            }
        }

        private static T Need<T>(Transform root, string path) where T : Component
        {
            var child = root.Find(path);
            if (child && child.TryGetComponent<T>(out var item)) return item;
            throw new InvalidOperationException("Check " + path + " under " + root.name + ". Expected " + typeof(T).Name + ".");
        }

        private static void CheckLink(Component owner, string field, UnityEngine.Object expected)
        {
            using (var data = new SerializedObject(owner))
            {
                var property = data.FindProperty(field);
                if (property == null || property.objectReferenceValue != expected)
                    throw new InvalidOperationException("Check " + owner.name + " > " + field + ". Expected " + expected.name + ".");
            }
        }

        private static void CheckRows(Button tab, RectTransform page, Button backButton, int count)
        {
            Selectable previous = tab;
            for (int row = 1; row <= count; ++row)
            {
                var next = previous.navigation.selectOnDown;
                if (!next || !next.transform.IsChildOf(page) || next.navigation.selectOnUp != previous ||
                    next.navigation.mode != Navigation.Mode.Explicit || !next.enabled || !next.interactable)
                    throw new InvalidOperationException("Check " + tab.name + " row " + row +
                        ". Its up/down link or enabled state needs attention.");
                previous = next;
            }
            if (previous.navigation.selectOnDown != backButton)
                throw new InvalidOperationException("The last row of " + tab.name + " should lead to Back.");
        }

        private static void Attach(RectTransform panel, Button[] buttons, Button backButton, Button saveButton,
            SettingsPrompt modal, KeyBindingDialog keyboardDialog, ControllerMappingDialog gamepadDialog, TMP_Text status)
        {
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName(Operation);
            try
            {
                var component = panel.GetComponent<SettingsMenuPolish>();
                if (!component) component = Undo.AddComponent<SettingsMenuPolish>(panel.gameObject);
                var existing = status.transform.parent.Find(HintName);
                TMP_Text label;
                if (existing)
                {
                    label = existing.GetComponent<TMP_Text>();
                    if (!label || (component.pending && component.pending != label))
                        throw new InvalidOperationException("Check the existing Unsaved Changes label on Settings Footer.");
                }
                else
                {
                    label = UnityEngine.Object.Instantiate(status, status.transform.parent, false);
                    label.name = HintName;
                    Undo.RegisterCreatedObjectUndo(label.gameObject, Operation);
                }
                Undo.RecordObject(label, Operation);
                Undo.RecordObject(label.gameObject, Operation);
                label.text = "Unsaved changes";
                label.raycastTarget = false;
                label.gameObject.SetActive(false);
                Undo.RecordObject(component, Operation);
                component.tabs = buttons;
                component.back = backButton;
                component.apply = saveButton;
                component.prompt = modal;
                component.keys = keyboardDialog;
                component.mapping = gamepadDialog;
                component.feedback = status;
                component.pending = label;
                component.enabled = true;
                EditorUtility.SetDirty(label);
                EditorUtility.SetDirty(component);
                PrefabUtility.RecordPrefabInstancePropertyModifications(component);
                EditorSceneManager.MarkSceneDirty(panel.gameObject.scene);
                Undo.CollapseUndoOperations(group);
            }
            catch
            {
                Undo.FlushUndoRecordObjects();
                Undo.RevertAllDownToGroup(group);
                throw;
            }
        }
#endif
    }
}
