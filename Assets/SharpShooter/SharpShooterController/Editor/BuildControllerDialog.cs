using SharpShooter.Gameplay;
using SharpShooter.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace SharpShooter.EditorTools
{
    internal static class BuildControllerDialog
    {
        private static readonly Color32 Cyan = new Color32(92, 235, 255, 255);
        private static readonly Color32 White = new Color32(234, 245, 255, 255);
        private static readonly Color32 Ink = new Color32(5, 19, 40, 255);

        internal static ControllerMappingDialog Create(RectTransform parent, SettingsPrompt prompt, TMP_FontAsset font)
        {
            var overlay = Fill(parent, "Controller Mapping Dialog");
            overlay.gameObject.SetActive(false);
            Undo.RegisterCreatedObjectUndo(overlay.gameObject, "Build Controller Settings");
            Paint(overlay, new Color32(0, 6, 21, 193), true);
            var card = Box(overlay, "Panel", 0, 0, 1000, 712);
            Paint(card, Ink, false);
            Paint(Box(card, "Accent", 0, 354, 1000, 4), Cyan, false);
            var title = Text(card, "Heading", font, "Button mapping", 0, 286, 912, 68, 46, Cyan, TextAlignmentOptions.Left, true);
            var hint = Text(card, "Hint", font, "Choose an action. Use Apply in Settings to save.",
                0, 222, 912, 54, 27, White, TextAlignmentOptions.Left);
            var overview = Fill(card, "Actions");
            var picker = Fill(card, "Choose button");
            picker.gameObject.SetActive(false);

            var rows = new Button[ControllerLayout.Actions.Length];
            var values = new TMP_Text[rows.Length];
            for (int i = 0; i < rows.Length; i++)
            {
                string name = ControllerLayout.Actions[i];
                int x = i % 2 == 0 ? -232 : 232;
                int y = i < 2 ? 84 : -107;
                var rect = Box(overview, name + " Button", x, y, 448, 170);
                rows[i] = Clickable(rect);
                Text(rect, "Action", font, name, 0, 32, 386, 54, 28, White, TextAlignmentOptions.Left);
                values[i] = Text(rect, "Binding", font, "", 0, -29, 386, 64, 36, Cyan, TextAlignmentOptions.Left, true);
            }
            var reset = Footer(overview, font, "Restore buttons", -232, false);
            var done = Footer(overview, font, "Done", 232, true);
            for (int i = 0; i < rows.Length; ++i)
            {
                var footer = i % 2 == 0 ? reset : done;
                Link(rows[i], rows[i ^ 1], i < 2 ? footer : rows[i - 2], i < 2 ? rows[i + 2] : footer);
            }
            Link(reset, done, rows[2], rows[0]);
            Link(done, reset, rows[3], rows[1]);

            var picks = new Button[ControllerLayout.Controls.Length];
            var owners = new TMP_Text[picks.Length];
            for (int i = 0; i < picks.Length; ++i)
            {
                int x = i % 2 == 0 ? -232 : 232;
                int y = 139 - i / 2 * 80;
                var rect = Box(picker, ControllerLayout.Controls[i], x, y, 448, 68);
                picks[i] = Clickable(rect);
                Text(rect, "Button", font, ControllerLayout.Labels[i], -92, 0, 218, 53, 27, White, TextAlignmentOptions.Left, true);
                owners[i] = Text(rect, "Action", font, "", 118, 0, 166, 52, 25, Cyan, TextAlignmentOptions.Right);
            }
            var back = Footer(picker, font, "Back", 0, false);
            for (int i = 0; i < picks.Length; ++i)
                Link(picks[i], picks[i ^ 1], i < 2 ? back : picks[i - 2], i >= picks.Length - 2 ? back : picks[i + 2]);
            back.navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnUp = picks[8], selectOnDown = picks[0], selectOnLeft = picks[8], selectOnRight = picks[9]
            };

            var dialog = overlay.gameObject.AddComponent<ControllerMappingDialog>();
            dialog.Configure(prompt, overview.gameObject, picker.gameObject, title, hint,
                rows, values, picks, owners, reset, done, back);
            EditorUtility.SetDirty(dialog);
            return dialog;
        }

        private static Button Footer(RectTransform parent, TMP_FontAsset font, string caption, int x, bool main)
        {
            var rect = Box(parent, caption, x, -278, 448, 80);
            var button = Clickable(rect, main);
            Text(rect, "Label", font, caption, 0, 0, 412, 68, 29, main ? Ink : White, TextAlignmentOptions.Center, true);
            return button;
        }

        private static RectTransform Box(RectTransform parent, string name, int x, int y, int width, int height)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(.5f, .5f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(width, height);
            return rt;
        }

        private static RectTransform Fill(RectTransform parent, string name)
        {
            var rect = Box(parent, name, 0, 0, 0, 0);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        private static Image Paint(RectTransform rect, Color tint, bool hit)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.color = tint;
            image.raycastTarget = hit;
            return image;
        }

        private static Button Clickable(RectTransform rect, bool main = false)
        {
            var image = Paint(rect, Color.white, true);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = main ? Cyan : new Color32(16, 39, 65, 255);
            colors.selectedColor = main ? new Color32(165, 247, 255, 255) : new Color32(22, 83, 107, 255);
            colors.highlightedColor = main ? new Color32(195, 250, 255, 255) : new Color32(22, 72, 98, 255);
            colors.pressedColor = main ? new Color32(65, 189, 209, 255) : new Color32(27, 97, 119, 255);
            colors.disabledColor = colors.normalColor;
            colors.fadeDuration = .08f;
            button.colors = colors;
            image.canvasRenderer.SetColor(colors.normalColor);
            return button;
        }

        private static TMP_Text Text(RectTransform parent, string name, TMP_FontAsset font, string content,
            int x, int y, int width, int height, float size, Color tint, TextAlignmentOptions align, bool bold = false)
        {
            var label = Box(parent, name, x, y, width, height).gameObject.AddComponent<TextMeshProUGUI>();
            label.font = font;
            label.text = content;
            label.color = tint;
            label.alignment = align;
            label.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            label.enableAutoSizing = true;
            label.fontSize = label.fontSizeMax = size;
            label.fontSizeMin = size * .68f;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.richText = false;
            label.raycastTarget = false;
            return label;
        }

        private static void Link(Button self, Button peer, Button up, Button down)
        {
            self.navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit, selectOnUp = up, selectOnDown = down,
                selectOnLeft = peer, selectOnRight = peer
            };
        }
    }
}
