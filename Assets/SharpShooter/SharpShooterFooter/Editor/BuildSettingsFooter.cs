using System;
using SharpShooter.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace SharpShooter.EditorTools
{
    internal static class BuildSettingsFooter
    {
        private const string Title = "Build Settings Footer";
        private const string DisplayRoot = "Settings Pages/Display Page/Display Controls";
        private static readonly Vector2 Bottom = new Vector2(.5f, 0);
        private static readonly Vector2 Center = new Vector2(.5f, .5f);
        private static readonly Color Ice = new Color32(92, 235, 255, 255);
        private static readonly Color Ink = new Color32(6, 20, 40, 255);
        private static readonly Color Light = new Color32(234, 245, 255, 255);
        private static readonly Color Soft = new Color32(189, 206, 227, 255);

        [MenuItem("Tools/Sharp Shooter/5 - Build Settings Footer")]
        private static void Install()
        {
            try
            {
                var panel = Selection.activeTransform as RectTransform;
                if (EditorApplication.isPlayingOrWillChangePlaymode || !panel ||
                    panel.name != "Settings Panel" || !panel.gameObject.scene.IsValid())
                    throw new InvalidOperationException("In Edit Mode select Settings Panel in the scene Hierarchy.");

                var canvas = panel.GetComponentInParent<Canvas>(true);
                if (!canvas) throw new InvalidOperationException("Settings Panel needs its parent canvas.");
                var parent = (RectTransform)canvas.transform;
                if (panel.Find("Settings Footer") || parent.Find("Settings Prompt") ||
                    panel.GetComponentInChildren<SettingsFooter>(true))
                    throw new InvalidOperationException("A footer or prompt already exists. No duplicate was added.");

                var view = Require<DisplaySettingsView>(panel, DisplayRoot);
                var fov = Require<Slider>(view.transform, "Field of view Row");
                var light = Require<Slider>(view.transform, "Brightness Row");
                var mode = Require<SettingsChoiceRow>(view.transform, "Display mode Row");
                var size = Require<SettingsChoiceRow>(view.transform, "Resolution Row");
                var back = Require<Button>(panel, "Back Button");
                var backLabel = back.GetComponentInChildren<TMP_Text>(true);
                var font = Require<TMP_Text>(panel, "Settings Tabs/Display Tab/Label").font;
                if (!font || !backLabel || !backLabel.font)
                    throw new InvalidOperationException("Check the TMP fonts on Back and Display.");
                var icon = DefaultsIcon();

                Undo.IncrementCurrentGroup();
                int group = Undo.GetCurrentGroup();
                Undo.SetCurrentGroupName(Title);
                try
                {
                    var footer = Box(panel, "Settings Footer", Bottom, 0, 0, 896, 90);
                    Undo.RegisterCreatedObjectUndo(footer.gameObject, Title);
                    var reset = Defaults(footer, font, icon);
                    var apply = MakeButton(footer, "Apply Button", "APPLY", backLabel.font, 34, true, 313.5f, 0, 269, 90);
                    apply.interactable = false;
                    apply.targetGraphic.canvasRenderer.SetColor(apply.colors.disabledColor);
                    var status = Text(Box(footer, "Status", Bottom, 0, 95, 896, 40),
                        font, "", 25, new Color32(176, 245, 255, 255), TextAlignmentOptions.Right);
                    var prompt = Modal(parent, font);
                    var binding = footer.gameObject.AddComponent<SettingsFooter>();
                    binding.Configure(view, fov, light, mode, size, back, reset, apply, prompt, status);
                    EditorUtility.SetDirty(binding);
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
            var child = parent.Find(path);
            if (child && child.TryGetComponent<T>(out var component)) return component;
            throw new InvalidOperationException($"Could not find {path} under {parent.name}. Check step 4.");
        }

        private static Sprite DefaultsIcon()
        {
            const string suffix = "/Editor/SharpShooterSettingsLayout.cs";
            foreach (string id in AssetDatabase.FindAssets("SharpShooterSettingsLayout t:MonoScript"))
            {
                string source = AssetDatabase.GUIDToAssetPath(id);
                if (!source.EndsWith(suffix, StringComparison.Ordinal)) continue;
                string path = source.Substring(0, source.Length - suffix.Length) + "/Icons/Defaults.png";
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (!importer) continue;
                if (importer.textureType != TextureImporterType.Sprite ||
                    importer.spriteImportMode != SpriteImportMode.Single || importer.mipmapEnabled ||
                    !importer.alphaIsTransparency || importer.textureCompression != TextureImporterCompression.Uncompressed)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.alphaIsTransparency = true;
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    importer.mipmapEnabled = false;
                    importer.SaveAndReimport();
                }
                var icon = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (icon) return icon;
            }
            return null;
        }

        private static RectTransform Box(RectTransform parent, string name, Vector2 anchor,
            float x, float y, float width, float height)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
            rt.sizeDelta = new Vector2(width, height);
            rt.anchoredPosition = new Vector2(x, y);
            return rt;
        }

        private static RectTransform Full(RectTransform parent, string name)
        {
            var r = Box(parent, name, Center, 0, 0, 0, 0);
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            return r;
        }

        private static Image Paint(RectTransform rt, Color color, bool hit = false)
        {
            var image = rt.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = hit;
            return image;
        }

        private static TMP_Text Text(RectTransform rect, TMP_FontAsset font, string caption, int size,
            Color ink, TextAlignmentOptions alignment, bool bold = true, bool wrap = false)
        {
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            label.font = font;
            label.text = caption;
            label.color = ink;
            label.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            label.fontSize = size;
            label.enableAutoSizing = true;
            label.fontSizeMax = size;
            label.fontSizeMin = size * .78f;
            label.alignment = alignment;
            label.raycastTarget = false;
            label.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            return label;
        }

        private static Button Clickable(RectTransform rect, bool main, bool quiet = false)
        {
            var image = Paint(rect, Color.white, true);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var c = button.colors;
            c.normalColor = main ? Ice : quiet ? Color.clear : (Color)new Color32(30, 58, 86, 255);
            c.highlightedColor = main ? new Color32(188, 249, 255, 255) : new Color32(33, 80, 112, 222);
            c.selectedColor = main ? Color.white : (Color)new Color32(31, 92, 122, 255);
            c.pressedColor = main ? new Color32(46, 184, 204, 255) : new Color32(23, 66, 94, 255);
            c.disabledColor = main ? (Color)new Color32(100, 132, 147, 255) : Color.clear;
            c.fadeDuration = .09f;
            button.colors = c;
            image.canvasRenderer.SetColor(c.normalColor);
            return button;
        }

        private static Button MakeButton(RectTransform parent, string name, string caption,
            TMP_FontAsset font, int size, bool main, float x, float y, float width, float height)
        {
            var rect = Box(parent, name, Bottom, x, y, width, height);
            var button = Clickable(rect, main);
            var label = Full(rect, "Label");
            label.sizeDelta = new Vector2(-20, -6);
            Text(label, font, caption, size, main ? Ink : Light, TextAlignmentOptions.Center, caption != "APPLY");
            return button;
        }

        private static Button Defaults(RectTransform footer, TMP_FontAsset font, Sprite icon)
        {
            var rect = Box(footer, "Defaults Button", Bottom, -13.5f, 0, 349, 90);
            var reset = Clickable(rect, false, true);
            if (icon)
            {
                var symbol = Paint(Box(rect, "Icon", Center, -62, 0, 34, 34), Soft);
                symbol.sprite = icon;
                symbol.preserveAspect = true;
            }
            Text(Box(rect, "Label", Center, icon ? 22 : 0, 0, 136, 74),
                font, "Defaults", 28, Soft, TextAlignmentOptions.Center);
            rect.gameObject.AddComponent<CanvasGroup>();
            return reset;
        }

        private static SettingsPrompt Modal(RectTransform parent, TMP_FontAsset font)
        {
            var overlay = Full(parent, "Settings Prompt");
            overlay.gameObject.SetActive(false);
            Undo.RegisterCreatedObjectUndo(overlay.gameObject, Title);
            Paint(overlay, new Color32(0, 7, 22, 201), true);
            var card = Box(overlay, "Dialog", Center, 0, 0, 848, 360);
            Paint(card, new Color32(8, 26, 48, 255));
            Paint(Box(card, "Accent", Center, 0, 177, 848, 6), Ice);
            var heading = Text(Box(card, "Title", Center, 0, 105, 768, 68), font,
                "Display settings", 42, Light, TextAlignmentOptions.Left);
            var message = Text(Box(card, "Message", Center, 0, 15, 768, 102), font,
                "", 29, Soft, TextAlignmentOptions.Left, false, true);
            var safe = MakeButton(card, "Cancel", "Cancel", font, 27, false, -263, 40, 242, 78);
            var alternate = MakeButton(card, "Discard", "Discard", font, 27, false, -24, 40, 196, 78);
            var primary = MakeButton(card, "Confirm", "Apply", font, 27, true, 239, 40, 290, 78);
            foreach (var button in new[] { safe, alternate, primary })
                button.gameObject.AddComponent<SettingsPromptCancel>();

            var prompt = overlay.gameObject.AddComponent<SettingsPrompt>();
            prompt.Configure(heading, message, safe, alternate, primary);
            EditorUtility.SetDirty(prompt);
            return prompt;
        }
    }
}
