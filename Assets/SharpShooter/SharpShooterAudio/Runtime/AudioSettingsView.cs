using SharpShooter.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SharpShooter.UI
{
    [DisallowMultipleComponent]
    public sealed class AudioSettingsView : SettingsSection
    {
        [SerializeField] private Slider master, music, effects;
        [SerializeField] private TMP_Text masterText, musicText, effectsText;
        [SerializeField] private AudioMuteSwitch mute;
        private AudioPreferences saved;

        public override string SectionTitle => "Audio";
        public override Selectable LastControl => mute.Control;
        public override bool HasChanges => !Read().Matches(saved);
        public override string PreferenceKey => AudioPreferences.Key;
        public override string EncodeDraft() => JsonUtility.ToJson(Read());

        private void OnEnable()
        {
            master.onValueChanged.AddListener(VolumeChanged);
            music.onValueChanged.AddListener(VolumeChanged);
            effects.onValueChanged.AddListener(VolumeChanged);
            mute.Changed += NotifyChanged;
            UpdateLabels();
        }

        private void OnDisable()
        {
            master.onValueChanged.RemoveListener(VolumeChanged);
            music.onValueChanged.RemoveListener(VolumeChanged);
            effects.onValueChanged.RemoveListener(VolumeChanged);
            mute.Changed -= NotifyChanged;
        }

        public override void LoadSaved()
        {
            saved = AudioPreferences.Load();
            Write(saved);
        }

        public override void RestoreDefaults() => Write(AudioPreferences.Defaults);
        public override void Discard() => Write(saved);
        public override void Accept() => saved = Read();

        private void VolumeChanged(float unused)
        {
            UpdateLabels();
            NotifyChanged();
        }

        private void UpdateLabels()
        {
            masterText.text = Mathf.RoundToInt(master.value) + "%";
            musicText.text = Mathf.RoundToInt(music.value) + "%";
            effectsText.text = Mathf.RoundToInt(effects.value) + "%";
        }

        private AudioPreferences Read()
        {
            var mix = AudioPreferences.Defaults;
            mix.master = Mathf.RoundToInt(master.value);
            mix.music = Mathf.RoundToInt(music.value);
            mix.effects = Mathf.RoundToInt(effects.value);
            mix.muted = mute.Value;
            return mix;
        }

        private void Write(AudioPreferences mix)
        {
            master.SetValueWithoutNotify(mix.master);
            music.SetValueWithoutNotify(mix.music);
            effects.SetValueWithoutNotify(mix.effects);
            mute.SetWithoutNotify(mix.muted);
            UpdateLabels();
        }

#if UNITY_EDITOR
        public void Configure(Slider all, TMP_Text allValue, Slider bgm, TMP_Text bgmValue,
            Slider sfx, TMP_Text sfxValue, AudioMuteSwitch muteControl)
        {
            master = all;
            masterText = allValue;
            music = bgm;
            musicText = bgmValue;
            effects = sfx;
            effectsText = sfxValue;
            mute = muteControl;
            saved = AudioPreferences.Defaults;
            Write(saved);
        }
#endif
    }
}
