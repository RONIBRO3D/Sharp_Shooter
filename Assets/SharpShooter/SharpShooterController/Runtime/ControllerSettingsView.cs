using SharpShooter.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SharpShooter.UI
{
    [DisallowMultipleComponent]
    public sealed class ControllerSettingsView : SettingsSection
    {
        [SerializeField] private Slider horizontal, vertical, dead;
        [SerializeField] private TMP_Text horizontalText, verticalText, deadText;
        [SerializeField] private AudioMuteSwitch invert;
        [SerializeField] private Button edit;
        [SerializeField] private ControllerMappingDialog dialog;
        [SerializeField] private ControllerLayout layout;
        private ControllerPreferences saved;
        private int[] draft;

        private int Horizontal => Mathf.RoundToInt(horizontal.value);
        private int Vertical => Mathf.RoundToInt(vertical.value);
        private int Dead => Mathf.RoundToInt(dead.value);
        public override string SectionTitle => "Controller";
        public override Selectable LastControl => edit;
        public override bool HasChanges => saved != null && !saved.Matches(Horizontal, Vertical, Dead, invert.Value, draft);
        public override string PreferenceKey => ControllerPreferences.Key;
        public override string EncodeDraft() => JsonUtility.ToJson(Read());

        private void OnEnable()
        {
            horizontal.onValueChanged.AddListener(ChangedValue);
            vertical.onValueChanged.AddListener(ChangedValue);
            dead.onValueChanged.AddListener(ChangedValue);
            invert.Changed += NotifyChanged;
            edit.onClick.AddListener(Open);
            Refresh();
        }

        private void OnDisable()
        {
            horizontal.onValueChanged.RemoveListener(ChangedValue);
            vertical.onValueChanged.RemoveListener(ChangedValue);
            dead.onValueChanged.RemoveListener(ChangedValue);
            invert.Changed -= NotifyChanged;
            edit.onClick.RemoveListener(Open);
            if (dialog) dialog.Hide();
        }

        private void Open()
        {
            if (draft == null) LoadSaved();
            dialog.Show(layout, draft, edit, NotifyChanged);
        }

        public override void LoadSaved()
        {
            saved = ControllerPreferences.Load(layout);
            Write(saved);
        }

        public override void RestoreDefaults() => Write(ControllerPreferences.Defaults(layout));
        public override void Discard() => Write(saved);
        public override void Accept() => saved = Read();

        private void ChangedValue(float _)
        {
            Refresh();
            NotifyChanged();
        }

        private void Refresh()
        {
            horizontalText.text = Horizontal + "%";
            verticalText.text = Vertical + "%";
            deadText.text = Dead + "%";
        }

        private ControllerPreferences Read() => new ControllerPreferences
        {
            horizontal = Horizontal, vertical = Vertical, deadZone = Dead,
            invertY = invert.Value, buttons = (int[])draft.Clone()
        };

        private void Write(ControllerPreferences data)
        {
            horizontal.SetValueWithoutNotify(data.horizontal);
            vertical.SetValueWithoutNotify(data.vertical);
            dead.SetValueWithoutNotify(data.deadZone);
            invert.SetWithoutNotify(data.invertY);
            draft = (int[])data.buttons.Clone();
            Refresh();
        }

#if UNITY_EDITOR
        public void Configure(Slider x, TMP_Text xText, Slider y, TMP_Text yText, Slider zone,
            TMP_Text zoneText, AudioMuteSwitch flip, Button open, ControllerMappingDialog popup, ControllerLayout model)
        {
            horizontal = x;
            horizontalText = xText;
            vertical = y;
            verticalText = yText;
            dead = zone;
            deadText = zoneText;
            invert = flip;
            edit = open;
            dialog = popup;
            layout = model;
            Write(ControllerPreferences.Defaults(layout));
        }
#endif
    }
}
