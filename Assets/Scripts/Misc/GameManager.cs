using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using System;

public class GameManager : MonoBehaviour
{
    [SerializeField] TMP_Text EnemiesLeftText;
    [SerializeField] GameObject YouWinText;
    [SerializeField] private GameOverPresentation gameOverPresentation;
    [Header("Game State Audio")]
    [SerializeField] private AudioSource gameAudioSource;
    [SerializeField] private AudioSource backgroundMusic;
    [SerializeField] private AudioClip victorySound;
    [SerializeField] private AudioClip gameOverSound;

    [Range(0f, 1f)]
    [SerializeField] private float victoryVolume = 0.8f;

    [Range(0f, 1f)]
    [SerializeField] private float gameOverVolume = 0.8f;

    private bool cleared;
    private int EnemiesLeft = 0;
    public enum GameState { Playing, Victory, GameOver }
    public GameState State { get; private set; } = GameState.Playing;
    public event Action GameEnded;
    const string ENEMIES_LEFT_String = "Enemies Left: ";

    private PlayerHealth defeatedPlayer;

    private void Awake()
    {
        if (EnemiesLeftText == null)
            Debug.LogError("Enemy counter text is missing.", this);

        if (YouWinText == null)
            Debug.LogError("Victory text is missing.", this);

        if (gameOverPresentation == null)
            Debug.LogError("Game Over presentation is missing.", this);
    }
    public void AdjustEnemiesLeft(int amount)
    {
        if (State != GameState.Playing || amount == 0) return;

        EnemiesLeft += amount;
        if (EnemiesLeftText != null)
        {
            EnemiesLeftText.text = ENEMIES_LEFT_String + EnemiesLeft.ToString();
        }
        cleared = EnemiesLeft == 0;
    }

    public void ReportPlayerDeath(PlayerHealth player)
    {
        if (State == GameState.Playing)
            defeatedPlayer = player;
    }

    private void LateUpdate()
    {
        if (State != GameState.Playing) return;

        if (cleared)
        {
            State = GameState.Victory;
            GameEnded?.Invoke();
            if (YouWinText != null)
            {
                YouWinText.SetActive(true);
            }
            PlayGameStateSound(victorySound, victoryVolume);
        }
        else if (defeatedPlayer != null)
        {
            State = GameState.GameOver;
            GameEnded?.Invoke();
            PlayGameStateSound(gameOverSound, gameOverVolume);
            if (gameOverPresentation != null)
            {
                gameOverPresentation.Show();
            }
            Destroy(defeatedPlayer.gameObject);
        }
    }

    private void PlayGameStateSound(AudioClip clip, float volume)
    {
        if (backgroundMusic != null)
        {
            backgroundMusic.Stop();
        }

        if (gameAudioSource == null || clip == null)
        {
            return;
        }

        gameAudioSource.PlayOneShot(clip, volume);
    }

    public void RestartLevelButton()
    {
        int currentSceneIndex = SceneManager.GetActiveScene().buildIndex;
        SceneManager.LoadScene(currentSceneIndex);
    }

    public void QuitGameButton()
    {
        Debug.LogWarning("This does not work in the Unity editor!");
        Application.Quit();
    }
}
