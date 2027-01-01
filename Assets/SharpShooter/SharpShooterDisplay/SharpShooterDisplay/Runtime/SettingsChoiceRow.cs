using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SharpShooter.UI
{
    // One keyboard/gamepad focus stop, with separate previous and next mouse targets.
    [RequireComponent(typeof(Button)), DisallowMultipleComponent]
    public sealed class SettingsChoiceRow : MonoBehaviour, IMoveHandler
    {
        [SerializeField] private Button previous;
        [SerializeField] private Button next;
        [SerializeField] private TMP_Text readout;
        private Button control;
        private string[] choices = Array.Empty<string>();

        public int Index { get; private set; }
        public event Action Changed;

        private void OnEnable()
        {
            control = GetComponent<Button>();
            previous.onClick.AddListener(Previous);
            next.onClick.AddListener(Next);
            control.onClick.AddListener(Next);
        }

        private void OnDisable()
        {
            previous.onClick.RemoveListener(Previous);
            next.onClick.RemoveListener(Next);
            control.onClick.RemoveListener(Next);
        }

        public void SetChoices(string[] labels, int initial)
        {
            if (labels == null || labels.Length == 0)
                throw new ArgumentException("At least one option is required.", nameof(labels));

            choices = labels;
            previous.gameObject.SetActive(labels.Length > 1);
            next.gameObject.SetActive(labels.Length > 1);
            SetIndexWithoutNotify(initial);
        }

        public void SetIndexWithoutNotify(int index)
        {
            if (choices.Length == 0) return;
            Index = Mathf.Clamp(index, 0, choices.Length - 1);
            readout.text = choices[Index];
        }

        private void Previous() => Step(-1);
        private void Next() => Step(1);

        private void Step(int delta)
        {
            if (!isActiveAndEnabled || !control.IsInteractable() || choices.Length < 2) return;
            control.Select();
            SetIndexWithoutNotify((Index + delta + choices.Length) % choices.Length);
            Changed?.Invoke();
        }

        public void OnMove(AxisEventData data)
        {
            if (data.moveDir == MoveDirection.Left) Previous();
            else if (data.moveDir == MoveDirection.Right) Next();
            else return;
            data.Use();
        }

#if UNITY_EDITOR
        public void Configure(Button left, Button right, TMP_Text value)
        {
            previous = left;
            next = right;
            readout = value;
        }
#endif
    }
}
