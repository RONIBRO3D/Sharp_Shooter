using System.Globalization;
using SharpShooter.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SharpShooter.UI
{
    [DisallowMultipleComponent]
    public sealed class MouseSettingsView : SettingsSection
    {
        [SerializeField] private Slider normal, scoped;
        [SerializeField] private TMP_Text normalText, scopedText;
        [SerializeField] private AudioMuteSwitch invert;
        [SerializeField] private Button edit;
        [SerializeField] private KeyBindingDialog dialog;
        [SerializeField] private MouseBindingLayout layout;
        private MousePreferences saved;
        private string[] draft;

        private int Sensitivity => Mathf.RoundToInt(normal.value) * 5;
        private int Aim => Mathf.RoundToInt(scoped.value) * 5;
        public override string SectionTitle => "Mouse & Keys";
        public override Selectable LastControl => edit;
        public override bool HasChanges => saved != null && !saved.Matches(Sensitivity, Aim, invert.Value, draft);
        public override string PreferenceKey => MousePreferences.Key;
        public override string EncodeDraft() => JsonUtility.ToJson(Read());

        private void OnEnable()
        {
            normal.onValueChanged.AddListener(Moved);
            scoped.onValueChanged.AddListener(Moved);
            invert.Changed += NotifyChanged;
            edit.onClick.AddListener(Open);
            Refresh();
        }

        private void OnDisable()
        {
            normal.onValueChanged.RemoveListener(Moved);
            scoped.onValueChanged.RemoveListener(Moved);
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
            saved = MousePreferences.Load(layout);
            Write(saved);
        }

        public override void RestoreDefaults() => Write(MousePreferences.Defaults(layout));
        public override void Discard() => Write(saved);
        public override void Accept() => saved = Read();

        private void Moved(float _)
        {
            Refresh();
            NotifyChanged();
        }

        private void Refresh()
        {
            string suffix = normalText.font && normalText.font.HasCharacter('×') ? "×" : "x";
            normalText.text = (Sensitivity / 100f).ToString("0.00", CultureInfo.InvariantCulture) + suffix;
            scopedText.text = Aim + "%";
        }

        private MousePreferences Read()
        {
            var data = MousePreferences.Defaults(layout);
            data.sensitivity = Sensitivity;
            data.aim = Aim;
            data.inverted = invert.Value;
            data.paths = (string[])draft.Clone();
            return data;
        }

        private void Write(MousePreferences data)
        {
            normal.SetValueWithoutNotify(data.sensitivity / 5);
            scoped.SetValueWithoutNotify(data.aim / 5);
            invert.SetWithoutNotify(data.inverted);
            draft = (string[])data.paths.Clone();
            Refresh();
        }

#if UNITY_EDITOR
        public void Configure(Slider mouse, TMP_Text mouseValue, Slider aim, TMP_Text aimValue,
            AudioMuteSwitch flip, Button open, KeyBindingDialog editor, MouseBindingLayout bindings)
        {
            normal = mouse;
            normalText = mouseValue;
            scoped = aim;
            scopedText = aimValue;
            invert = flip;
            edit = open;
            dialog = editor;
            layout = bindings;
            Write(MousePreferences.Defaults(layout));
        }
#endif
    }
}
