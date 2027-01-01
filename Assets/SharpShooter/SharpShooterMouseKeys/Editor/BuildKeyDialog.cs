using SharpShooter.Gameplay;
using SharpShooter.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace SharpShooter.EditorTools
{
    internal static class BuildKeyDialog
    {
        private static readonly Color32 Cyan = new Color32(92, 235, 255, 255);
        private static readonly Color32 White = new Color32(234, 245, 255, 255);
        private static readonly Color32 Ink = new Color32(5, 19, 40, 255);

        internal static KeyBindingDialog Create(RectTransform parent, SettingsPrompt prompt, TMP_FontAsset font,
            MouseBindingLayout layout)
        {
            var overlay = Fill(parent, "Key Binding Dialog");
            overlay.gameObject.SetActive(false);
            Undo.RegisterCreatedObjectUndo(overlay.gameObject, "Build Mouse and Keys");
            Paint(overlay, new Color32(0, 6, 21, 193), true);
            var card = Box(overlay, "Panel", 0, 0, 1000, 712);
            Paint(card, Ink, false);
            Paint(Box(card, "Accent", 0, 354, 1000, 4), Cyan, false);
            Text(card, "Heading", font, "Key bindings", 0, 286, 912, 68, 46, Cyan, TextAlignmentOptions.Left, true);
            var hint = Text(card, "Hint", font, "Choose an action. Use Apply in Settings to save.",
                0, 222, 912, 54, 27, White, TextAlignmentOptions.Left);
            var group = card.gameObject.AddComponent<CanvasGroup>();

            var rows = new Button[layout.slots.Length];
            var labels = new TMP_Text[rows.Length];
            for (int i = 0; i < rows.Length; ++i)
            {
                string name = layout.slots[i].label;
                int x = i % 2 == 0 ? -232 : 232;
                int y = 136 - (i / 2) * 102;
                var rect = Box(card, name + " Button", x, y, 448, 88);
                rows[i] = Clickable(rect);
                Text(rect, "Label", font, name, -110, 0, 184, 60, 28, White, TextAlignmentOptions.Left);
                labels[i] = Text(rect, "Binding", font, "", 96, 0, 212, 60, 28, Cyan, TextAlignmentOptions.Right, true);
            }

            var reset = Clickable(Box(card, "Restore keys", -232, -271, 448, 82));
            Text((RectTransform)reset.transform, "Label", font, "Restore keys", 0, 0, 412, 72, 29,
                White, TextAlignmentOptions.Center, true);
            var done = Clickable(Box(card, "Done", 232, -271, 448, 82), true);
            Text((RectTransform)done.transform, "Label", font, "Done", 0, 0, 412, 72, 29,
                Ink, TextAlignmentOptions.Center, true);
            for (int i = 0; i < rows.Length; ++i)
            {
                var footer = i % 2 == 0 ? reset : done;
                Link(rows[i], rows[i ^ 1], i < 2 ? footer : rows[i - 2], i >= rows.Length - 2 ? footer : rows[i + 2]);
            }
            Link(reset, done, rows[rows.Length - 2], rows[0]);
            Link(done, reset, rows[rows.Length - 1], rows[1]);

            var shield = Fill(overlay, "Capture Input");
            Paint(shield, Color.clear, true);
            shield.gameObject.SetActive(false);
            var dialog = overlay.gameObject.AddComponent<KeyBindingDialog>();
            dialog.Configure(prompt, rows, labels, hint, reset, done, shield.gameObject, group);
            EditorUtility.SetDirty(dialog);
            return dialog;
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
