using System;
using SharpShooter.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace SharpShooter.EditorTools
{
    internal static class InstallSettingsTabs
    {
        private const string ActionName = "Enable Tab Switching";
        private static readonly string[] Names = { "Display", "Audio", "Mouse & Keys", "Controller" };

        [MenuItem("Tools/Sharp Shooter/3 - Enable Tab Switching")]
        private static void Install()
        {
            var panel = Selection.activeTransform as RectTransform;
            if (EditorApplication.isPlayingOrWillChangePlaymode || !panel ||
                !panel.gameObject.scene.IsValid() || panel.name != "Settings Panel")
            {
                EditorUtility.DisplayDialog("Sharp Shooter", "Select Settings Panel in the scene Hierarchy in Edit Mode.", "OK");
                return;
            }
            if (panel.GetComponent<SettingsTabGroup>() || panel.Find("Settings Pages"))
            {
                EditorUtility.DisplayDialog("Sharp Shooter", "A tab group or Settings Pages already exists. Nothing was changed.", "OK");
                return;
            }

            Undo.IncrementCurrentGroup();
            int undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName(ActionName);
            try
            {
                Build(panel);
                EditorSceneManager.MarkSceneDirty(panel.gameObject.scene);
                Undo.CollapseUndoOperations(undoGroup);
            }
            catch (Exception error)
            {
                Undo.FlushUndoRecordObjects();
                Undo.RevertAllDownToGroup(undoGroup);
                EditorUtility.DisplayDialog("Sharp Shooter", error.Message, "OK");
            }
        }

        private static T Child<T>(Transform parent, string path) where T : Component
        {
            Transform target = parent.Find(path);
            if (target && target.TryGetComponent<T>(out var component)) return component;
            throw new InvalidOperationException($"Expected {typeof(T).Name} at {parent.name}/{path}. Check the layout from step 2.");
        }

        private static RectTransform AddRect(RectTransform parent, string name, float top, float bottom)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(0, bottom);
            rt.offsetMax = new Vector2(0, -top);
            Undo.RegisterCreatedObjectUndo(go, ActionName);
            return rt;
        }

        private static void Build(RectTransform panel)
        {
            // Check the entire generated hierarchy before creating anything.
            var back = Child<Button>(panel, "Back Button");
            var strip = Child<RectTransform>(panel, "Settings Tabs");
            int count = Names.Length;
            var buttons = new Button[count];
            var labels = new Graphic[count];
            var icons = new Graphic[count];
            var lines = new GameObject[count];
            for (int i = 0; i < count; ++i)
            {
                var button = Child<Button>(strip, Names[i] + " Tab");
                if (button.GetComponent<SettingsTabButton>())
                    throw new InvalidOperationException(button.name + " already has a tab controller.");
                buttons[i] = button;
                labels[i] = Child<Graphic>(button.transform, "Label");
                icons[i] = Child<Graphic>(button.transform, "Icon");
                lines[i] = Child<RectTransform>(button.transform, "Active Line").gameObject;
            }

            var group = Undo.AddComponent<SettingsTabGroup>(panel.gameObject);
            var pages = AddRect(panel, "Settings Pages", 234, 140);
            var tabs = new SettingsTabButton[count];
            for (int i = 0; i < count; ++i)
            {
                var page = AddRect(pages, Names[i] + " Page", 0, 0);
                Undo.RecordObject(page.gameObject, ActionName);
                page.gameObject.SetActive(i == 0);
                var tab = Undo.AddComponent<SettingsTabButton>(buttons[i].gameObject);
                Undo.RecordObject(tab, ActionName);
                tab.Configure(group, buttons[i], icons[i], labels[i], lines[i], page.gameObject);
                EditorUtility.SetDirty(tab);
                tabs[i] = tab;

                SetNavigation(buttons[i], buttons[(i+count-1)%count], buttons[(i+1)%count], back);
            }
            Undo.RecordObject(group, ActionName);
            group.Configure(tabs, back);
            EditorUtility.SetDirty(group);
            SetNavigation(back, null, null, buttons[0]);
            SetInitialFocus(panel, back, buttons[0]);
        }

        private static void SetNavigation(Button button, Button left, Button right, Button vertical)
        {
            Undo.RecordObject(button, ActionName);
            button.navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnLeft = left, selectOnRight = right,
                selectOnUp = vertical, selectOnDown = vertical
            };
            PrefabUtility.RecordPrefabInstancePropertyModifications(button);
            EditorUtility.SetDirty(button);
        }

        private static void SetInitialFocus(RectTransform panel, Button back, Button display)
        {
            // Update only the previous Back reference. Keep custom focus choices intact.
            foreach (var owner in panel.GetComponentsInParent<MonoBehaviour>(true))
            {
                if (!owner || owner.GetType().Name != "SettingsNavigation") continue;
                var serialized = new SerializedObject(owner);
                var first = serialized.FindProperty("firstSettingsControl");
                if (first == null || first.propertyType != SerializedPropertyType.ObjectReference) continue;
                var previous = first.objectReferenceValue;
                if (previous == back) first.objectReferenceValue = display;
                else if (previous == back.gameObject) first.objectReferenceValue = display.gameObject;
                else if (previous == back.transform) first.objectReferenceValue = display.transform;
                else continue;
                serialized.ApplyModifiedProperties();
                return;
            }
        }
    }
}
