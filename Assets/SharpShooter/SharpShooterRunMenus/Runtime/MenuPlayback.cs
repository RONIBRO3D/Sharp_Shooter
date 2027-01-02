using SharpShooter.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace SharpShooter.RunMenus
{
    // A single menu voice per scene. GameplayAudioSettings still owns the BGM
    // and effects gains. GameManager remains the only owner of ending cues.
    [DisallowMultipleComponent]
    public sealed class MenuPlayback : MonoBehaviour
    {
        [SerializeField] RunMusic tracks;
        [SerializeField] AudioSource menu;
        [SerializeField] Button play, apply;
        [SerializeField] AudioSource gameplay;
        [SerializeField] GameplayAudioSettings audioSettings;
        AudioPreferences levels;
        bool menuActive, suspended, hadDraft;
        float fade;
        public AudioSource MenuSource => menu;
        public RunMusic Tracks => tracks;

        void Start()
        {
            if (!play) return;
            play.onClick.AddListener(StopMenu);
            StartMenu();
        }

        void StartMenu()
        {
            if (menuActive) return;
            menuActive = true;
            levels = AudioPreferences.Load();
            fade = 0;
            var clip = tracks ? tracks.MenuMusic : null;
            if (!clip || (gameplay && clip == gameplay.clip)) return;
            menu.clip = clip;
            menu.loop = true;
            menu.ignoreListenerPause = true;
            menu.ignoreListenerVolume = true;
            menu.volume = 0;
            menu.Play();
        }

        // The existing footer disables Apply after a successful commit, a
        // discard or closing the panel. Reload once on that edge, not every frame.
        void LateUpdate()
        {
            if (!menuActive || !apply) return;
            bool dirty = apply.isActiveAndEnabled && apply.interactable;
            if (hadDraft && !dirty) RefreshLevels();
            hadDraft = dirty;
        }

        void Update()
        {
            if (!menuActive || !menu.clip || fade >= 1f) return;
            fade = Mathf.Min(1f, fade + Time.unscaledDeltaTime / .14f);
            ApplyVolume();
        }

        void ApplyVolume()
        {
            menu.volume = .2f * levels.MusicGain * Mathf.SmoothStep(0, 1, fade);
        }

        // The existing footer saves only on Apply. A dirty draft must never
        // change playback or the saved gameplay gain.
        public void RefreshLevels()
        {
            if (!menuActive) return;
            var saved = AudioPreferences.Load();
            if (saved.Matches(levels)) return;
            levels = saved;
            ApplyVolume();
            if (audioSettings && audioSettings.isActiveAndEnabled)
            {
                // Its OnDisable restores the baseline before OnEnable reapplies it.
                audioSettings.enabled = false;
                audioSettings.enabled = true;
            }
        }

        public void EnterPause()
        {
            suspended = gameplay && gameplay.isPlaying;
            if (suspended) gameplay.Pause();
            StartMenu();
        }

        public void LeavePause()
        {
            StopMenu();
            if (suspended && gameplay) gameplay.UnPause();
            suspended = false;
        }

        public void StopBoth()
        {
            StopMenu();
            suspended = false;
            if (gameplay) gameplay.Stop();
        }

        void StopMenu()
        {
            menuActive = hadDraft = false;
            if (menu) menu.Stop();
        }

        void OnDisable()
        {
            if (play) play.onClick.RemoveListener(StopMenu);
            StopMenu();
        }

#if UNITY_EDITOR
        public void Configure(RunMusic asset, AudioSource voice, Button startButton,
                              AudioSource bgm, GameplayAudioSettings settings)
        {
            tracks = asset;
            menu = voice;
            play = startButton;
            gameplay = bgm;
            audioSettings = settings;
        }
#endif
    }
}
