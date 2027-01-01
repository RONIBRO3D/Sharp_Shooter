using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SharpShooter.UI
{
    // The modal lives on the canvas so the dimmer covers the full screen.
    [DisallowMultipleComponent]
    public sealed class SettingsPrompt : MonoBehaviour
    {
        [SerializeField] private TMP_Text heading, message;
        [SerializeField] private Button safe, alternate, primary;
        [SerializeField] private TMP_Text safeText, alternateText, primaryText;

        private Action cancel, confirm, other;
        public bool Open => gameObject.activeSelf;

        public void Show(string title, string body, string cancelText, Action onCancel,
            string acceptText, Action onAccept, string otherText = null, Action onOther = null)
        {
            heading.text = title;
            message.text = body;
            safeText.text = cancelText;
            primaryText.text = acceptText;
            alternateText.text = otherText ?? string.Empty;
            cancel = onCancel;
            confirm = onAccept;
            other = onOther;

            bool three = other != null;
            alternate.gameObject.SetActive(three);
            SetPosition(safe, three ? -263 : -198, three ? 242 : 372);
            SetPosition(primary, three ? 239 : 198, three ? 290 : 372);
            if (three) SetPosition(alternate, -24, 196);
            Link(safe, primary, three ? alternate : primary);
            Link(alternate, safe, primary);
            Link(primary, three ? alternate : safe, safe);
            transform.SetAsLastSibling();
            gameObject.SetActive(true);
            safe.Select();
        }

        private static void SetPosition(Button button, float x, float width)
        {
            var rect = (RectTransform)button.transform;
            rect.sizeDelta = new Vector2(width, 78);
            rect.anchoredPosition = new Vector2(x, 40);
        }

        private static void Link(Button button, Button left, Button right)
        {
            button.navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit, selectOnLeft = left, selectOnRight = right,
                selectOnUp = left, selectOnDown = right
            };
        }

        private void OnEnable()
        {
            safe.onClick.AddListener(Cancel);
            primary.onClick.AddListener(Confirm);
            alternate.onClick.AddListener(Other);
        }

        private void OnDisable()
        {
            safe.onClick.RemoveListener(Cancel);
            primary.onClick.RemoveListener(Confirm);
            alternate.onClick.RemoveListener(Other);
        }

        // A click on the backdrop must not drop keyboard or gamepad focus.
        private void LateUpdate()
        {
            var system = EventSystem.current;
            if (!system) return;
            var current = system.currentSelectedGameObject;
            if (!current || !current.transform.IsChildOf(transform)) safe.Select();
        }

        public void SetBody(string body) => message.text = body;
        public void Hide()
        {
            gameObject.SetActive(false);
            cancel = confirm = other = null;
        }

        public void Cancel() => Finish(cancel);
        private void Confirm() => Finish(confirm);
        private void Other() => Finish(other);

        private void Finish(Action answer)
        {
            if (!Open || answer == null) return;
            Hide();
            answer();
        }

#if UNITY_EDITOR
        public void Configure(TMP_Text title, TMP_Text body, Button first, Button second, Button third)
        {
            heading = title;
            message = body;
            safe = first;
            alternate = second;
            primary = third;
            safeText = safe.GetComponentInChildren<TMP_Text>(true);
            alternateText = alternate.GetComponentInChildren<TMP_Text>(true);
            primaryText = primary.GetComponentInChildren<TMP_Text>(true);
        }
#endif
    }
}
