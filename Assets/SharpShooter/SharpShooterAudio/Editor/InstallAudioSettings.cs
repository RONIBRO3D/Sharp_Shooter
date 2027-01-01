using System;
using SharpShooter.Gameplay;
using SharpShooter.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace SharpShooter.EditorTools
{
    internal static class InstallAudioSettings
    {
        private const string AddPage = "Build Audio Settings";
        private const string Connect = "Connect Gameplay Audio";
        private const string Display = "Settings Pages/Display Page/Display Controls/";
        private static readonly Vector2 Center = new Vector2(.5f, .5f);

        [MenuItem("Tools/Sharp Shooter/7 - Build Audio Settings")]
        private static void Build() => Run(AddPage, BuildPage);

        [MenuItem("Tools/Sharp Shooter/8 - Connect Gameplay Audio")]
        private static void ConnectAudio() => Run(Connect, ConnectGame);

        private static void Run(string title, Action<GameObject> install)
        {
            var selection = Selection.activeGameObject;
            if (EditorApplication.isPlayingOrWillChangePlaymode || !selection ||
                !selection.scene.IsValid() || !selection.scene.isLoaded || PrefabStageUtility.GetCurrentPrefabStage() != null)
            {
                EditorUtility.DisplayDialog("Sharp Shooter", "Exit Play Mode and select " +
                    (title == AddPage ? "Settings Panel in MainMenu." : "GameManager in MainLevel."), "OK");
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

        private static void BuildPage(GameObject selected)
        {
            if (selected.name != "Settings Panel")
                throw new InvalidOperationException("In MainMenu select Settings Panel in the Hierarchy.");
            var panel = selected.transform;
            var page = Need<RectTransform>(panel, "Settings Pages/Audio Page");
            if (page.childCount > 0 || selected.GetComponentInChildren<AudioSettingsView>(true))
                throw new InvalidOperationException("The Audio page already contains controls. Nothing was added.");
            Need<SettingsFooter>(panel, "Settings Footer");
            var tab = Need<Button>(panel, "Settings Tabs/Audio Tab");
            var back = Need<Button>(panel, "Back Button");
            var sliders = Need<Slider>(panel, Display + "Brightness Row");
            var displayLast = Need<Button>(panel, Display + "Resolution Row");
            var focus = Need<SettingsBackNavigation>(panel, "Back Button");
            Need<TMP_Text>(sliders.transform, "Label");
            Need<TMP_Text>(sliders.transform, "Value");
            Need<RectTransform>(sliders.transform, "Divider");
            var settings = AudioPreferences.Defaults;

            var root = Rect(page, "Audio Controls");
            Stretch(root, 0, 1);
            Undo.RegisterCreatedObjectUndo(root.gameObject, AddPage);

            var master = CopySlider(root, sliders, 0, "Master volume", settings.master, out var masterText);
            var music = CopySlider(root, sliders, 1, "Music", settings.music, out var musicText);
            var effects = CopySlider(root, sliders, 2, "Sound effects", settings.effects, out var effectsText);
            var mute = MuteRow(root, sliders);
            Link(master, tab, music);
            Link(music, master, effects);
            Link(effects, music, mute.Control);
            Link(mute.Control, effects, back);

            var view = root.gameObject.AddComponent<AudioSettingsView>();
            view.Configure(master, masterText, music, musicText, effects, effectsText, mute);
            EditorUtility.SetDirty(view);

            // Keep the existing left/right links across the tab bar.
            Undo.RecordObject(tab, AddPage);
            var nav = tab.navigation;
            nav.mode = Navigation.Mode.Explicit;
            nav.selectOnDown = master;
            tab.navigation = nav;
            EditorUtility.SetDirty(tab);
            PrefabUtility.RecordPrefabInstancePropertyModifications(tab);

            Undo.RecordObject(focus, AddPage);
            focus.Configure(displayLast, mute.Control);
            EditorUtility.SetDirty(focus);
            PrefabUtility.RecordPrefabInstancePropertyModifications(focus);
        }

        private static Slider CopySlider(RectTransform parent, Slider template, int row, string title,
            int value, out TMP_Text text)
        {
            var slider = UnityEngine.Object.Instantiate(template, parent, false);
            slider.name = title + " Row";
            Stretch((RectTransform)slider.transform, .75f - row * .25f, 1 - row * .25f);
            slider.onValueChanged = new Slider.SliderEvent();
            slider.minValue = 0;
            slider.maxValue = 100;
            slider.wholeNumbers = true;
            slider.SetValueWithoutNotify(value);
            Need<TMP_Text>(slider.transform, "Label").text = title;
            text = Need<TMP_Text>(slider.transform, "Value");
            text.text = value + "%";
            return slider;
        }

        private static AudioMuteSwitch MuteRow(RectTransform parent, Slider template)
        {
            var row = Rect(parent, "Mute all Row");
            Stretch(row, 0, .25f);
            var background = row.gameObject.AddComponent<Image>();
            background.color = new Color32(92, 235, 255, 45);
            background.raycastTarget = true;
            var button = row.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            button.colors = template.colors;
            background.canvasRenderer.SetColor(template.colors.normalColor);

            UnityEngine.Object.Instantiate(Need<RectTransform>(template.transform, "Divider"), row, false).name = "Divider";
            var title = UnityEngine.Object.Instantiate(Need<TMP_Text>(template.transform, "Label"), row, false);
            title.name = "Label";
            title.text = "Mute all";
            title.raycastTarget = false;
            var label = UnityEngine.Object.Instantiate(Need<TMP_Text>(template.transform, "Value"), row, false);
            label.name = "Value";
            label.rectTransform.anchoredPosition = new Vector2(736, 0);
            label.raycastTarget = false;
            var track = Draw(row, "Track", new Vector2(0, .5f), 854, 84, 40);
            var handle = Draw(track.rectTransform, "Handle", Center, -21, 30, 28);
            var result = row.gameObject.AddComponent<AudioMuteSwitch>();
            result.Configure(button, label, track, handle);
            return result;
        }

        private static Image Draw(RectTransform parent, string name, Vector2 anchor, int x, int width, int height)
        {
            var rt = Rect(parent, name);
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = Center;
            rt.anchoredPosition = new Vector2(x, 0);
            rt.sizeDelta = new Vector2(width, height);
            var image = rt.gameObject.AddComponent<Image>();
            image.raycastTarget = false;
            return image;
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

        private static void ConnectGame(GameObject selected)
        {
            foreach (var root in selected.scene.GetRootGameObjects())
            {
                if (root.GetComponentInChildren<GameplayAudioSettings>(true))
                    throw new InvalidOperationException("Gameplay Audio is already connected in this scene.");
            }

            MonoBehaviour manager = null;
            foreach (var script in selected.GetComponents<MonoBehaviour>())
                if (script && script.GetType().Name == "GameManager") { manager = script; break; }
            if (!manager)
                throw new InvalidOperationException("In MainLevel select the GameManager object.");

            using (var data = new SerializedObject(manager))
            {
                var bgm = data.FindProperty("backgroundMusic") ?? data.FindProperty("backgroundMusicSource");
                var cues = data.FindProperty("gameAudioSource");
                var music = bgm?.objectReferenceValue as AudioSource;
                if (!music)
                    throw new InvalidOperationException("Check the Background Music reference on GameManager. No audio source was changed.");
                if (cues != null && cues.objectReferenceValue == music)
                    throw new InvalidOperationException("Background Music and game cues need separate sources. Check GameManager.");
                var component = Undo.AddComponent<GameplayAudioSettings>(selected);
                Undo.RecordObject(component, Connect);
                component.Configure(music);
                EditorUtility.SetDirty(component);
                PrefabUtility.RecordPrefabInstancePropertyModifications(component);
            }
        }
    }
}
