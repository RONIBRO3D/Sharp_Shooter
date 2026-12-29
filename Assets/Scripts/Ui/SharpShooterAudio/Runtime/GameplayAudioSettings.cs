using UnityEngine;

namespace SharpShooter.Gameplay
{
    // Keep the original clip volumes and playback logic. The listener scales all normal
    // effects, including temporary AudioSources made by AudioSource.PlayClipAtPoint.
    [DisallowMultipleComponent, DefaultExecutionOrder(-9500)]
    public sealed class GameplayAudioSettings : MonoBehaviour
    {
        [SerializeField] private AudioSource backgroundMusic;

        private float originalListener, originalMusic;
        private bool originalIgnore, applied;

        private void OnEnable()
        {
            if (applied) return;
            if (!backgroundMusic)
            {
                Debug.LogError("Gameplay Audio needs the GameManager background music source.", this);
                return;
            }

            var levels = AudioPreferences.Load();
            originalListener = AudioListener.volume;
            originalMusic = backgroundMusic.volume;
            originalIgnore = backgroundMusic.ignoreListenerVolume;

            // Route only the music separately so zero effects volume still allows music.
            backgroundMusic.volume = originalMusic * (originalIgnore ? 1f : originalListener) * levels.MusicGain;
            backgroundMusic.ignoreListenerVolume = true;
            AudioListener.volume = originalListener * levels.EffectsGain;
            applied = true;
        }

        private void OnDisable()
        {
            if (!applied) return;
            AudioListener.volume = originalListener;
            if (backgroundMusic)
            {
                backgroundMusic.ignoreListenerVolume = originalIgnore;
                backgroundMusic.volume = originalMusic;
            }
            applied = false;
        }

#if UNITY_EDITOR
        public void Configure(AudioSource musicSource) => backgroundMusic = musicSource;
#endif
    }
}
