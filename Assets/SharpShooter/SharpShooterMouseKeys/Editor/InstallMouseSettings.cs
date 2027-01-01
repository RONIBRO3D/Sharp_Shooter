using System;
using SharpShooter.Gameplay;
using SharpShooter.UI;
using StarterAssets;
using TMPro;
using UnityEngine.InputSystem;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace SharpShooter.EditorTools
{
    internal static class InstallMouseSettings
    {
        private const string AddPage = "Build Mouse and Keys";
        private const string Connect = "Connect Mouse and Keys";
        private const string Display = "Settings Pages/Display Page/Display Controls/";
        private const string Snapshot = "SharpShooter.MouseKeys.Install.v1";

        [MenuItem("Tools/Sharp Shooter/10 - Build Mouse and Keys")]
        private static void Build() => Run(AddPage, BuildPage);

        [MenuItem("Tools/Sharp Shooter/9 - Connect Mouse and Keys")]
        private static void ConnectPlayer() => Run(Connect, ConnectGame);

        private static void Run(string title, Action<GameObject> install)
        {
            var selection = Selection.activeGameObject;
            if (EditorApplication.isPlayingOrWillChangePlaymode || !selection ||
                !selection.scene.IsValid() || !selection.scene.isLoaded || PrefabStageUtility.GetCurrentPrefabStage() != null)
            {
                EditorUtility.DisplayDialog("Sharp Shooter", "Exit Play Mode and select " +
                    (title == AddPage ? "Settings Panel in MainMenu." : "Player in MainLevel."), "OK");
                return;
            }

            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName(title);
            try
            {
                install(selection);
                EditorSceneManager.MarkSceneDirty(selection.scene);
                Undo.CollapseUndoOperations(group);
                SceneView.RepaintAll();
                Debug.Log(title + " complete. Save the scene.", selection);
            }
            catch (Exception error)
            {
                Undo.FlushUndoRecordObjects();
                Undo.RevertAllDownToGroup(group);
                EditorUtility.DisplayDialog("Sharp Shooter", error.Message, "OK");
            }
        }

        private static T Need<T>(Transform parent, string path) where T : Component
        {
            var child = parent.Find(path);
            if (child && child.TryGetComponent<T>(out var value)) return value;
            throw new InvalidOperationException($"Expected {path} under {parent.name}. Check the earlier settings steps.");
        }

        private static void ConnectGame(GameObject selected)
        {
            var player = selected.GetComponent<PlayerInput>();
            var inputs = selected.GetComponent<StarterAssetsInputs>();
            var controller = selected.GetComponent<FirstPersonController>();
            if (!player || !inputs || !controller)
                throw new InvalidOperationException("Select Player in MainLevel, the object with Player Input, Starter Assets Inputs and First Person Controller.");
            if (MonoImporter.GetExecutionOrder(MonoScript.FromMonoBehaviour(controller)) <= -8000)
                throw new InvalidOperationException("First Person Controller must run after Gameplay Mouse Settings. Check Script Execution Order.");

            var layout = ReadMouseBindings.From(player);
            GameObject scope = null;
            foreach (var behaviour in selected.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (!behaviour || behaviour.GetType().Name != "ActiveWeapon") continue;
                using (var data = new SerializedObject(behaviour))
                {
                    var field = data.FindProperty("ZoomVignette") ?? data.FindProperty("zoomVignette") ??
                                data.FindProperty("_zoomVignette");
                    scope = field?.objectReferenceValue as GameObject;
                    if (!scope && field?.objectReferenceValue is Component component) scope = component.gameObject;
                    if (scope) break;
                }
            }
            if (!scope)
                throw new InvalidOperationException("Check the Zoom Vignette field on Active Weapon under Player. It must point to the zoom overlay.");

            var settings = selected.GetComponent<GameplayMouseSettings>();
            if (!settings) settings = Undo.AddComponent<GameplayMouseSettings>(selected);
            Undo.RecordObject(settings, Connect);
            settings.Configure(player, inputs, scope, layout);
            EditorUtility.SetDirty(settings);
            PrefabUtility.RecordPrefabInstancePropertyModifications(settings);

            // No asset edits or scene-to-scene references. Running 9 again refreshes this snapshot.
            SessionState.SetString(Snapshot, JsonUtility.ToJson(layout));
        }

        private static void BuildPage(GameObject selected)
        {
            if (selected.name != "Settings Panel")
                throw new InvalidOperationException("Select Settings Panel in MainMenu.");
            var panel = selected.transform;
            var page = Need<RectTransform>(panel, "Settings Pages/Mouse & Keys Page");
            var canvas = selected.GetComponentInParent<Canvas>(true);
            if (!canvas) throw new InvalidOperationException("Settings Panel needs a parent Canvas.");
            var parent = (RectTransform)canvas.transform;
            if (page.childCount > 0 || parent.Find("Key Binding Dialog") ||
                selected.GetComponentInChildren<MouseSettingsView>(true))
                throw new InvalidOperationException("Mouse & Keys already contains controls. No duplicate was added.");
            string snapshot = SessionState.GetString(Snapshot, "");
            if (string.IsNullOrEmpty(snapshot))
                throw new InvalidOperationException("Run 9 - Connect Mouse and Keys on Player in MainLevel, save, then run step 10 in the same Unity session.");
            var layout = JsonUtility.FromJson<MouseBindingLayout>(snapshot);
            var prompt = Need<SettingsPrompt>(parent, "Settings Prompt");
            Need<SettingsFooter>(panel, "Settings Footer");
            var tab = Need<Button>(panel, "Settings Tabs/Mouse & Keys Tab");
            var back = Need<Button>(panel, "Back Button");
            var focus = Need<SettingsBackNavigation>(panel, "Back Button");
            var sliders = Need<Slider>(panel, Display + "Brightness Row");
            var displayLast = Need<Button>(panel, Display + "Resolution Row");
            var arrow = Need<RectTransform>(displayLast.transform, "Next/Icon");
            var mute = Need<AudioMuteSwitch>(panel, "Settings Pages/Audio Page/Audio Controls/Mute all Row");
            var font = Need<TMP_Text>(sliders.transform, "Label").font;

            var root = Rect(page, "Mouse Controls");
            Stretch(root, 0, 1);
            Undo.RegisterCreatedObjectUndo(root.gameObject, AddPage);

            var normal = CopySlider(root, sliders, 0, "Mouse sensitivity", 60, 20, out var normalText);
            var scoped = CopySlider(root, sliders, 1, "Aim sensitivity", 30, 15, out var scopedText);
            // Clone the existing toggle, with independent track/handle and no audio listeners.
            var invert = UnityEngine.Object.Instantiate(mute, root, false);
            invert.name = "Invert Y axis Row";
            Stretch((RectTransform)invert.transform, .25f, .5f);
            Need<TMP_Text>(invert.transform, "Label").text = "Invert Y axis";
            invert.Control.onClick = new Button.ButtonClickedEvent();
            invert.SetWithoutNotify(false);
            var edit = EditRow(root, sliders, arrow);
            Link(normal, tab, scoped);
            Link(scoped, normal, invert.Control);
            Link(invert.Control, scoped, edit);
            Link(edit, invert.Control, back);

            var dialog = BuildKeyDialog.Create(parent, prompt, font, layout);
            var view = root.gameObject.AddComponent<MouseSettingsView>();
            view.Configure(normal, normalText, scoped, scopedText, invert, edit, dialog, layout);
            EditorUtility.SetDirty(view);

            Undo.RecordObject(tab, AddPage);
            var nav = tab.navigation;
            nav.mode = Navigation.Mode.Explicit;
            nav.selectOnDown = normal;
            tab.navigation = nav;
            EditorUtility.SetDirty(tab);
            PrefabUtility.RecordPrefabInstancePropertyModifications(tab);

            Undo.RecordObject(focus, AddPage);
            focus.Configure(displayLast, mute.Control, edit);
            EditorUtility.SetDirty(focus);
            PrefabUtility.RecordPrefabInstancePropertyModifications(focus);
        }

        private static Slider CopySlider(RectTransform parent, Slider template, int row, string title,
            int maximum, int value, out TMP_Text text)
        {
            var slider = UnityEngine.Object.Instantiate(template, parent, false);
            slider.name = title + " Row";
            Stretch((RectTransform)slider.transform, .75f - row * .25f, 1 - row * .25f);
            slider.onValueChanged = new Slider.SliderEvent();
            slider.minValue = 2;
            slider.maxValue = maximum;
            slider.wholeNumbers = true;
            slider.SetValueWithoutNotify(value);
            Need<TMP_Text>(slider.transform, "Label").text = title;
            text = Need<TMP_Text>(slider.transform, "Value");
            text.text = "";
            return slider;
        }

        private static Button EditRow(RectTransform root, Slider template, RectTransform icon)
        {
            var row = Rect(root, "Key bindings Row");
            Stretch(row, 0, .25f);
            var image = row.gameObject.AddComponent<Image>();
            image.color = new Color32(92, 235, 255, 45);
            var button = row.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.colors = template.colors;
            image.canvasRenderer.SetColor(template.colors.normalColor);
            UnityEngine.Object.Instantiate(Need<RectTransform>(template.transform, "Divider"), row, false).name = "Divider";
            var title = UnityEngine.Object.Instantiate(Need<TMP_Text>(template.transform, "Label"), row, false);
            title.name = "Label";
            title.text = "Key bindings";
            var label = UnityEngine.Object.Instantiate(Need<TMP_Text>(template.transform, "Value"), row, false);
            label.name = "Value";
            label.text = "Edit";
            label.rectTransform.anchoredPosition = new Vector2(790, 0);
            var arrow = UnityEngine.Object.Instantiate(icon, row, false);
            arrow.name = "Icon";
            arrow.anchoredPosition = new Vector2(879, 0);
            arrow.sizeDelta = new Vector2(34, 34);
            return button;
        }

        private static RectTransform Rect(RectTransform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            return rect;
        }

        private static void Stretch(RectTransform rect, float bottom, float top)
        {
            rect.anchorMin = new Vector2(0, bottom);
            rect.anchorMax = new Vector2(1, top);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static void Link(Selectable control, Selectable up, Selectable down)
        {
            control.navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit, selectOnUp = up, selectOnDown = down
            };
        }

    }
}
