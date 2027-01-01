using System;
using SharpShooter.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace SharpShooter.EditorTools
{
    internal static class BuildDisplayControls
    {
        private const string Title = "Build Display Controls";
        private const string TabPath = "Settings Tabs/Display Tab";
        private const string PagePath = "Settings Pages/Display Page";
        private static readonly Color Ice = new Color32(92, 235, 255, 255);
        private static readonly Color TextColor = new Color32(234, 245, 255, 255);
        private static readonly Color Focus = new Color32(92, 235, 255, 45);

        [MenuItem("Tools/Sharp Shooter/4 - Build Display Controls")]
        private static void Install()
        {
            try
            {
                var panel = Selection.activeTransform as RectTransform;
                if (EditorApplication.isPlayingOrWillChangePlaymode || !panel ||
                    panel.name != "Settings Panel" || !panel.gameObject.scene.IsValid())
                    throw new InvalidOperationException("Exit Play Mode and select Settings Panel in the scene Hierarchy.");

                var page = Require<RectTransform>(panel, PagePath);
                var tab = Require<Button>(panel, TabPath);
                var back = Require<Button>(panel, "Back Button");
                var font = Require<TMP_Text>(panel, TabPath + "/Label").font;
                if (!font) throw new InvalidOperationException("The Display tab label needs its TMP font.");
                if (page.childCount != 0 || back.GetComponent<SettingsBackNavigation>())
                    throw new InvalidOperationException("The Display page already has content or navigation. Nothing was added.");

                // Import only the two existing chevrons from the earlier icon set.
                var left = Icon("Previous");
                var right = Icon("Next");
                Undo.IncrementCurrentGroup();
                int group = Undo.GetCurrentGroup();
                Undo.SetCurrentGroupName(Title);
                try
                {
                    Populate(page, tab, back, font, left, right);
                    EditorSceneManager.MarkSceneDirty(panel.gameObject.scene);
                    Undo.CollapseUndoOperations(group);
                    SceneView.RepaintAll();
                }
                catch
                {
                    Undo.FlushUndoRecordObjects();
                    Undo.RevertAllDownToGroup(group);
                    throw;
                }
            }
            catch (Exception error)
            {
                EditorUtility.DisplayDialog("Sharp Shooter", error.Message, "OK");
            }
        }

        private static T Require<T>(Transform parent, string path) where T : Component
        {
            var item = parent.Find(path);
            if (item && item.TryGetComponent<T>(out var result)) return result;
            throw new InvalidOperationException($"Missing {path} under Settings Panel. Check the layout from steps 2 and 3.");
        }

        private static Sprite Icon(string name)
        {
            const string suffix = "/Editor/SharpShooterSettingsLayout.cs";
            foreach (string id in AssetDatabase.FindAssets("SharpShooterSettingsLayout t:MonoScript"))
            {
                string file = AssetDatabase.GUIDToAssetPath(id);
                if (!file.EndsWith(suffix, StringComparison.Ordinal)) continue;
                string path = file.Substring(0, file.Length - suffix.Length) + "/Icons/" + name + ".png";
                if (!(AssetImporter.GetAtPath(path) is TextureImporter importer)) continue;
                if (importer.textureType != TextureImporterType.Sprite ||
                    importer.spriteImportMode != SpriteImportMode.Single || importer.mipmapEnabled ||
                    !importer.alphaIsTransparency || importer.textureCompression != TextureImporterCompression.Uncompressed)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.alphaIsTransparency = true;
                    importer.mipmapEnabled = false;
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    importer.SaveAndReimport();
                }
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sprite) return sprite;
            }
            // Text chevrons allow an install even if the old editor helper was removed.
            return null;
        }

        private static void Populate(RectTransform page, Button tab, Button back, TMP_FontAsset font,
            Sprite left, Sprite right)
        {
            var root = Stretch(page, "Display Controls");
            Undo.RegisterCreatedObjectUndo(root.gameObject, Title);
            var fov = SliderRow(root, 0, "Field of view", font, 30, 90, 40, out var fovText);
            var brightness = SliderRow(root, 1, "Brightness", font, 50, 150, 100, out var lightText);
            var mode = ChoiceRow(root, 2, "Display mode", "Fullscreen", font, left, right);
            var initialSize = DisplaySettingsView.SizeLabel(font, new Vector2Int(1920, 1080));
            var resolution = ChoiceRow(root, 3, "Resolution", initialSize, font, left, right);
            var modeButton = mode.GetComponent<Button>();
            var sizeButton = resolution.GetComponent<Button>();
            Vertical(fov, tab, brightness);
            Vertical(brightness, fov, modeButton);
            Vertical(modeButton, brightness, sizeButton);
            Vertical(sizeButton, modeButton, back);

            var view = root.gameObject.AddComponent<DisplaySettingsView>();
            view.Configure(fov, fovText, brightness, lightText, mode, resolution);

            var returnPath = Undo.AddComponent<SettingsBackNavigation>(back.gameObject);
            Undo.RecordObject(returnPath, Title);
            returnPath.Configure(sizeButton);
            EditorUtility.SetDirty(returnPath);

            Undo.RecordObject(tab, Title);
            var nav = tab.navigation;
            nav.mode = Navigation.Mode.Explicit;
            nav.selectOnDown = fov;
            tab.navigation = nav;
            PrefabUtility.RecordPrefabInstancePropertyModifications(tab);
            EditorUtility.SetDirty(tab);
        }

        private static void Vertical(Selectable control, Selectable up, Selectable down)
        {
            control.navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit, selectOnUp = up, selectOnDown = down
            };
        }

        private static RectTransform Create(RectTransform parent, string name)
        {
            var child = new GameObject(name, typeof(RectTransform));
            child.layer = parent.gameObject.layer;
            var rt = (RectTransform)child.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        private static RectTransform Stretch(RectTransform parent, string name)
        {
            var rt = Create(parent, name);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.sizeDelta = rt.anchoredPosition = Vector2.zero;
            return rt;
        }

        // Horizontal positions use the approved 896-unit page. Each row takes a quarter of its height.
        private static RectTransform Box(RectTransform parent, string name, float x, float width, float height)
        {
            var rt = Create(parent, name);
            rt.anchorMin = rt.anchorMax = new Vector2(0, .5f);
            rt.anchoredPosition = new Vector2(x + width / 2, 0);
            rt.sizeDelta = new Vector2(width, height);
            return rt;
        }

        private static Image Paint(RectTransform rect, Color color, bool clickable = false)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = clickable;
            return image;
        }

        private static TMP_Text Text(RectTransform rect, TMP_FontAsset font, string value,
            float size, Color color, TextAlignmentOptions alignment, bool bold)
        {
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.text = value;
            text.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            text.fontSize = size;
            text.alignment = alignment;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.enableAutoSizing = true;
            text.fontSizeMin = size * .78f;
            text.fontSizeMax = size;
            text.color = color;
            text.raycastTarget = false;
            return text;
        }

        private static RectTransform Row(RectTransform parent, int index, string title, TMP_FontAsset font)
        {
            var row = Stretch(parent, title + " Row");
            row.anchorMin = new Vector2(0, .75f - index * .25f);
            row.anchorMax = new Vector2(1, 1 - index * .25f);
            var rule = Stretch(row, "Divider");
            rule.anchorMax = new Vector2(1, 0);
            rule.pivot = new Vector2(.5f, 0);
            rule.sizeDelta = new Vector2(0, 2);
            Paint(rule, new Color32(131, 181, 221, 56));
            Text(Box(row, "Label", 0, 365, 76), font, title, 32, TextColor, TextAlignmentOptions.Left, false);
            return row;
        }

        private static void Tint(Selectable control, Image surface)
        {
            control.targetGraphic = surface;
            control.transition = Selectable.Transition.ColorTint;
            var colors = control.colors;
            colors.normalColor = new Color(1, 1, 1, 0);
            colors.highlightedColor = new Color(1, 1, 1, .45f);
            colors.selectedColor = new Color(1, 1, 1, .85f);
            colors.pressedColor = Color.white;
            colors.fadeDuration = .08f;
            control.colors = colors;
            surface.canvasRenderer.SetColor(colors.normalColor);
        }

        private static Slider SliderRow(RectTransform root, int index, string name, TMP_FontAsset font,
            int min, int max, int initial, out TMP_Text value)
        {
            var row = Row(root, index, name, font);
            var surface = Paint(row, Focus);
            // Only the slider area accepts pointer input. Labels cannot accidentally change a value.
            Paint(Box(row, "Hit Area", 372, 410, 88), Color.clear, true);
            var track = Box(row, "Track", 385, 384, 7);
            Paint(track, new Color32(53, 81, 107, 255));
            float normalized = Mathf.InverseLerp(min, max, initial);
            var fill = Stretch(track, "Fill");
            fill.anchorMax = new Vector2(normalized, 1);
            Paint(fill, Ice);
            var handleArea = Box(row, "Handle Area", 385, 384, 34);
            var handle = Stretch(handleArea, "Handle");
            handle.anchorMin = new Vector2(normalized, 0);
            handle.anchorMax = new Vector2(normalized, 1);
            handle.sizeDelta = new Vector2(16, 0);
            Paint(handle, new Color32(199, 252, 255, 255));

            value = Text(Box(row, "Value", 786, 110, 76), font, "", 31, Ice, TextAlignmentOptions.Right, true);
            var slider = row.gameObject.AddComponent<Slider>();
            slider.direction = Slider.Direction.LeftToRight;
            slider.maxValue = max;
            slider.minValue = min;
            slider.wholeNumbers = true;
            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.SetValueWithoutNotify(initial);
            Tint(slider, surface);
            return slider;
        }

        private static SettingsChoiceRow ChoiceRow(RectTransform parent, int index, string title,
            string initial, TMP_FontAsset font, Sprite left, Sprite right)
        {
            var row = Row(parent, index, title, font);
            var surface = Paint(row, Focus);
            var control = row.gameObject.AddComponent<Button>();
            Tint(control, surface);
            Paint(Box(row, "Cycle", 459, 363, 86), Color.clear, true);
            var readout = Text(Box(row, "Value", 459, 363, 76), font, initial, 30, TextColor,
                TextAlignmentOptions.Center, true);
            var previous = Arrow(row, "Previous", 385, left, font, "<");
            var next = Arrow(row, "Next", 822, right, font, ">");
            var choice = row.gameObject.AddComponent<SettingsChoiceRow>();
            choice.Configure(previous, next, readout);
            return choice;
        }

        private static Button Arrow(RectTransform parent, string name, float x, Sprite sprite,
            TMP_FontAsset font, string fallback)
        {
            var rect = Box(parent, name, x, 74, 86);
            var surface = Paint(rect, Focus, true);
            var glyph = Box(rect, "Icon", 17, 40, 40);
            if (sprite)
            {
                var image = Paint(glyph, Ice);
                image.sprite = sprite;
                image.preserveAspect = true;
            }
            else Text(glyph, font, fallback, 32, Ice, TextAlignmentOptions.Center, false);
            var button = rect.gameObject.AddComponent<Button>();
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            Tint(button, surface);
            return button;
        }
    }
}
