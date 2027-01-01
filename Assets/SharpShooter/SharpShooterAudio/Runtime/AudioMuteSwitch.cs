using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SharpShooter.UI
{
    [RequireComponent(typeof(Button)), DisallowMultipleComponent]
    public sealed class AudioMuteSwitch : MonoBehaviour, IMoveHandler
    {
        [SerializeField] private Button control;
        [SerializeField] private TMP_Text readout;
        [SerializeField] private Image track, handle;
        public bool Value { get; private set; }
        public Button Control => control;
        public event Action Changed;

        private void OnEnable() => control.onClick.AddListener(Toggle);
        private void OnDisable() => control.onClick.RemoveListener(Toggle);
        private void Toggle() => SetValue(!Value);

        public void OnMove(AxisEventData data)
        {
            if (!control.IsInteractable()) return;
            if (data.moveDir == MoveDirection.Left) SetValue(false);
            else if (data.moveDir == MoveDirection.Right) SetValue(true);
            else return;
            data.Use();
        }

        private void SetValue(bool value)
        {
            if (Value == value) return;
            SetWithoutNotify(value);
            Changed?.Invoke();
        }

        public void SetWithoutNotify(bool value)
        {
            Value = value;
            readout.text = value ? "On" : "Off";
            readout.color = value ? new Color32(92, 235, 255, 255) : new Color32(234, 245, 255, 255);
            track.color = value ? new Color32(19, 87, 107, 255) : new Color32(42, 68, 94, 255);
            handle.color = value ? new Color32(92, 235, 255, 255) : new Color32(170, 194, 219, 255);
            handle.rectTransform.anchoredPosition = new Vector2(value ? 21 : -21, 0);
        }

#if UNITY_EDITOR
        public void Configure(Button button, TMP_Text label, Image background, Image thumb)
        {
            control = button;
            readout = label;
            track = background;
            handle = thumb;
            SetWithoutNotify(false);
        }
#endif
    }
}
