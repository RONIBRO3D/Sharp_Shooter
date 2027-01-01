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
    internal static class InstallControllerSettings
    {
        private const string AddPage = "Build Controller Settings";
        private const string Connect = "Connect Controller";
        private const string Display = "Settings Pages/Display Page/Display Controls/";
        private const string MousePage = "Settings Pages/Mouse & Keys Page/Mouse Controls/";
        private const string Snapshot = "SharpShooter.Controller.Install.v1";

        [MenuItem("Tools/Sharp Shooter/12 - Build Controller Settings")]
        private static void Build() => Run(AddPage, BuildPage);

        [MenuItem("Tools/Sharp Shooter/11 - Connect Controller")]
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
            if (MonoImporter.GetExecutionOrder(MonoScript.FromMonoBehaviour(controller)) <= -16000)
                throw new InvalidOperationException("First Person Controller must run after Gameplay Controller Settings. Check Script Execution Order.");

            var mouse = selected.GetComponent<GameplayMouseSettings>();
            if (!mouse)
                throw new InvalidOperationException("Select the same Player that has Gameplay Mouse Settings from step 9.");
            string map;
            using (var data = new SerializedObject(mouse))
                map = data.FindProperty("layout.map")?.stringValue;
            if (string.IsNullOrEmpty(map))
                throw new InvalidOperationException("Could not find the existing Mouse & Keys gameplay map. Check step 9.");
            InputActionAsset asset;
            using (var data = new SerializedObject(player))
                asset = data.FindProperty("m_Actions")?.objectReferenceValue as InputActionAsset;
            if (!asset) asset = player.actions;
            if (!asset)
                throw new InvalidOperationException("Assign the input action asset on Player Input.");

            // Verify both device types on a temporary copy before editing the scene.
            var layout = ReadControllerBindings.From(asset, map);
            var settings = selected.GetComponent<GameplayControllerSettings>();
            if (!settings) settings = Undo.AddComponent<GameplayControllerSettings>(selected);
            Undo.RecordObject(settings, Connect);
            settings.Configure(player, inputs, controller, asset, layout);
            EditorUtility.SetDirty(settings);
            PrefabUtility.RecordPrefabInstancePropertyModifications(settings);
            SessionState.SetString(Snapshot, JsonUtility.ToJson(layout));
        }

        private static void BuildPage(GameObject selected)
        {
            if (selected.name != "Settings Panel")
                throw new InvalidOperationException("Select Settings Panel in MainMenu.");
            var panel = selected.transform;
            var page = Need<RectTransform>(panel, "Settings Pages/Controller Page");
            var canvas = selected.GetComponentInParent<Canvas>(true);
            if (!canvas) throw new InvalidOperationException("Settings Panel needs a parent Canvas.");
            var parent = (RectTransform)canvas.transform;
            if (page.childCount > 0 || parent.Find("Controller Mapping Dialog") ||
                selected.GetComponentInChildren<ControllerSettingsView>(true))
                throw new InvalidOperationException("The Controller page already contains controls. No duplicate was added.");
            string snapshot = SessionState.GetString(Snapshot, "");
            if (string.IsNullOrEmpty(snapshot))
                throw new InvalidOperationException("Run 11 - Connect Controller on Player in MainLevel. Save and run step 12 in the same Unity session.");
            var layout = JsonUtility.FromJson<ControllerLayout>(snapshot);
            var prompt = Need<SettingsPrompt>(parent, "Settings Prompt");
            Need<SettingsFooter>(panel, "Settings Footer");
            var tab = Need<Button>(panel, "Settings Tabs/Controller Tab");
            var back = Need<Button>(panel, "Back Button");
            var focus = Need<SettingsBackNavigation>(panel, "Back Button");
            var slider = Need<Slider>(panel, Display + "Brightness Row");
            var displayLast = Need<Button>(panel, Display + "Resolution Row");
            var audioLast = Need<Button>(panel, "Settings Pages/Audio Page/Audio Controls/Mute all Row");
            var invertSource = Need<AudioMuteSwitch>(panel, MousePage + "Invert Y axis Row");
            var mouseLast = Need<Button>(panel, MousePage + "Key bindings Row");
            var font = Need<TMP_Text>(slider.transform, "Label").font;
            var defaults = ControllerPreferences.Defaults(layout);

            var root = Rect(page, "Controller Controls");
            Stretch(root, 0, 1);
            Undo.RegisterCreatedObjectUndo(root.gameObject, AddPage);
            var horizontal = CopySlider(root, slider, 0, "Horizontal look", 1, 100, defaults.horizontal, out var xText);
            var vertical = CopySlider(root, slider, 1, "Vertical look", 1, 100, defaults.vertical, out var yText);
            var dead = CopySlider(root, slider, 2, "Stick dead zone", 0, 40, defaults.deadZone, out var deadText);

            var invert = UnityEngine.Object.Instantiate(invertSource, root, false);
            invert.name = "Invert Y axis Row";
            Stretch((RectTransform)invert.transform, .2f, .4f);
            invert.Control.onClick = new Button.ButtonClickedEvent();
            invert.SetWithoutNotify(false);
            var edit = UnityEngine.Object.Instantiate(mouseLast, root, false);
            edit.name = "Button mapping Row";
            Stretch((RectTransform)edit.transform, 0, .2f);
            Need<TMP_Text>(edit.transform, "Label").text = "Button mapping";
            edit.onClick = new Button.ButtonClickedEvent();
            Link(horizontal, tab, vertical);
            Link(vertical, horizontal, dead);
            Link(dead, vertical, invert.Control);
            Link(invert.Control, dead, edit);
            Link(edit, invert.Control, back);

            var dialog = BuildControllerDialog.Create(parent, prompt, font);
            var view = root.gameObject.AddComponent<ControllerSettingsView>();
            view.Configure(horizontal, xText, vertical, yText, dead, deadText, invert, edit, dialog, layout);
            EditorUtility.SetDirty(view);
            Undo.RecordObject(tab, AddPage);
            var nav = tab.navigation;
            nav.mode = Navigation.Mode.Explicit;
            nav.selectOnDown = horizontal;
            tab.navigation = nav;
            EditorUtility.SetDirty(tab);
            PrefabUtility.RecordPrefabInstancePropertyModifications(tab);

            Undo.RecordObject(focus, AddPage);
            focus.Configure(displayLast, audioLast, mouseLast, edit);
            EditorUtility.SetDirty(focus);
            PrefabUtility.RecordPrefabInstancePropertyModifications(focus);
        }

        private static Slider CopySlider(RectTransform parent, Slider template, int row, string title,
            int minimum, int maximum, int value, out TMP_Text text)
        {
            var slider = UnityEngine.Object.Instantiate(template, parent, false);
            slider.name = title + " Row";
            Stretch((RectTransform)slider.transform, .8f - row * .2f, 1 - row * .2f);
            slider.onValueChanged = new Slider.SliderEvent();
            slider.minValue = minimum;
            slider.maxValue = maximum;
            slider.wholeNumbers = true;
            slider.SetValueWithoutNotify(value);
            Need<TMP_Text>(slider.transform, "Label").text = title;
            text = Need<TMP_Text>(slider.transform, "Value");
            text.text = "";
            return slider;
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
