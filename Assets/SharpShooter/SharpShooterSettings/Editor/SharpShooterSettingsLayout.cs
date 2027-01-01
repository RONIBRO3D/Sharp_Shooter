// Editor-only layout helpers for the 896 x 852 Settings Panel.
// Each command runs explicitly, preserves existing navigation, and supports Undo.
using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace SharpShooter.EditorTools
{
    internal static class SharpShooterSettingsLayout
    {
        private const string Menu = "Tools/Sharp Shooter/";
        private static readonly Vector2 Center = new Vector2(.5f, .5f);
        private static readonly Vector2 TopLeft = new Vector2(0, 1);
        private static readonly Color Ice = new Color32(92, 235, 255, 255);
        private static readonly Color Muted = new Color32(177, 198, 225, 255);

        private static RectTransform Panel()
        {
            var panel = Selection.activeTransform as RectTransform;
            if (EditorApplication.isPlayingOrWillChangePlaymode || !panel ||
                panel.name != "Settings Panel" || !panel.gameObject.scene.IsValid())
                throw new InvalidOperationException("In Edit Mode select Settings Panel in the scene Hierarchy.");
            if (panel.GetComponent<LayoutGroup>() != null)
                throw new InvalidOperationException("Settings Panel uses a Layout Group. This layout expects manually positioned children.");
            return panel;
        }

        private static Sprite LoadIcon(string iconName)
        {
            const string suffix = "/Editor/SharpShooterSettingsLayout.cs";
            foreach (var guid in AssetDatabase.FindAssets("SharpShooterSettingsLayout t:MonoScript"))
            {
                var source = AssetDatabase.GUIDToAssetPath(guid);
                if (!source.EndsWith(suffix, StringComparison.Ordinal)) continue;
                var path = source.Substring(0, source.Length - suffix.Length) + "/Icons/" + iconName + ".png";
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (!importer) continue;
                if (importer.textureType != TextureImporterType.Sprite ||
                    importer.spriteImportMode != SpriteImportMode.Single ||
                    importer.mipmapEnabled || !importer.alphaIsTransparency ||
                    importer.textureCompression != TextureImporterCompression.Uncompressed)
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
            throw new FileNotFoundException("Keep the Editor and Icons folders together. Could not load " + iconName + ".png");
        }

        private static RectTransform Rect(RectTransform parent, string name, Vector2 anchor,
            float x, float y, float w, float h)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
            rt.sizeDelta = new Vector2(w,h);
            rt.anchoredPosition = new Vector2(x,y);
            return rt;
        }

        private static Image Graphic(RectTransform rect, Color color, Sprite sprite = null)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            image.preserveAspect = sprite != null;
            return image;
        }

        [MenuItem(Menu + "1 - Add Back Arrow")]
        private static void AddArrow() => Run("Add Back Arrow", (panel) =>
        {
            var back = panel.Find("Back Button") as RectTransform;
            if (!back || !back.GetComponent<Button>())
                throw new InvalidOperationException("Expected a Back Button directly under Settings Panel.");
            var label = back.GetComponentInChildren<TextMeshProUGUI>(true);
            if (!label || label.transform.parent != back || back.GetComponent<LayoutGroup>())
                throw new InvalidOperationException("Expected the existing TMP label directly inside Back Button with no Layout Group.");
            if (back.Find("Back Arrow"))
                throw new InvalidOperationException("Back Arrow already exists. No duplicate was added.");

            var sprite = LoadIcon("BackArrow");
            var arrow = Rect(back, "Back Arrow", Center, -57, 0, 36, 36);
            Undo.RegisterCreatedObjectUndo(arrow.gameObject, "Add Back Arrow");
            Graphic(arrow, label.color, sprite);
            var rt = label.rectTransform;
            Undo.RecordObject(rt, "Center Back label with icon");
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = Center;
            rt.offsetMin = new Vector2(36, 0);
            rt.offsetMax = Vector2.zero;
            PrefabUtility.RecordPrefabInstancePropertyModifications(rt);
        });

        [MenuItem(Menu + "2 - Add Settings Tabs")]
        private static void AddTabs() => Run("Add Settings Tabs", (panel) =>
        {
            if (panel.Find("Settings Tabs"))
                throw new InvalidOperationException("Settings Tabs already exists. No duplicate was added.");
            var font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
            if (!font) font = TMP_Settings.defaultFontAsset;
            if (!font) throw new InvalidOperationException("Assign the default TMP font in your project.");
            var sprites = new[] { LoadIcon("Display"), LoadIcon("Audio"), LoadIcon("MouseKeys"), LoadIcon("Controller") };
            var strip = Rect(panel,"Settings Tabs",TopLeft,0,-122,896,90);
            Undo.RegisterCreatedObjectUndo(strip.gameObject,"Add Settings Tabs");
            Graphic(Rect(strip,"Divider",Vector2.zero,0,0,896,2),new Color32(118,172,218,97));
            AddTab(strip, "Display", 0, 174, sprites[0], font, true);
            AddTab(strip, "Audio", 206, 146, sprites[1], font, false);
            AddTab(strip, "Mouse & Keys", 385, 260, sprites[2], font, false);
            AddTab(strip, "Controller", 680, 216, sprites[3], font, false);
        });

        private static void AddTab(RectTransform strip, string caption, float x, float width,
            Sprite icon, TMP_FontAsset font, bool active)
        {
            var tab = Rect(strip, caption + " Tab", TopLeft, x, 0, width, 90);
            var surface = Graphic(tab, new Color32(92,235,255,66));
            surface.raycastTarget = true;
            var button = tab.gameObject.AddComponent<Button>();
            button.targetGraphic = surface;
            var tint = button.colors;
            tint.normalColor = new Color(1,1,1,0);
            tint.highlightedColor = new Color(1,1,1,.54f);
            tint.selectedColor = new Color(1,1,1,.73f);
            tint.pressedColor = new Color(1,1,1,1f);
            tint.fadeDuration = .1f;
            button.colors = tint;
            surface.canvasRenderer.SetColor(tint.normalColor);
            var ink = active ? Ice : Muted;
            var label = Rect(tab,"Label", Center, 22, 0, width-48, 66).gameObject.AddComponent<TextMeshProUGUI>();
            label.font = font;
            label.fontStyle = FontStyles.Bold;
            label.fontSize = 27;
            label.enableAutoSizing = true;
            label.fontSizeMin = 18;
            label.fontSizeMax = 27;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.text = caption;
            label.color = ink;
            label.raycastTarget = false;
            label.alignment = TextAlignmentOptions.Center;
            float labelWidth = Mathf.Min(width-48, label.GetPreferredValues(caption, 1000, 90).x);
            Graphic(Rect(tab,"Icon",Center,-labelWidth/2-5,0,34,34), ink, icon);
            var indicator = Rect(tab,"Active Line",Vector2.zero,0,0,width,4);
            Graphic(indicator,Ice);
            indicator.gameObject.SetActive(active);
        }

        private static void Run(string label, Action<RectTransform> build)
        {
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName(label);
            try
            {
                var panel = Panel();
                build(panel);
                Undo.CollapseUndoOperations(group);
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(panel.gameObject.scene);
                SceneView.RepaintAll();
            }
            catch (Exception e)
            {
                Undo.RevertAllDownToGroup(group);
                EditorUtility.DisplayDialog("Sharp Shooter",e.Message,"OK");
            }
        }
    }
}
