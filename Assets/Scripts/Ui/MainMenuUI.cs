using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuUI : MonoBehaviour
{
    private const string GameplayScene = "MainLevel";

    [SerializeField] private GameObject quitButton;

    private bool isLoading;

    private void Awake()
    {
        Time.timeScale = 1f;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (quitButton != null)
        {
            quitButton.SetActive(Application.platform != RuntimePlatform.WebGLPlayer);
        }
        else
        {
            Debug.LogError("Quit Button reference is missing.", this);
        }
    }

    public void PlayGame()
    {
        if (isLoading) return;

        if (!Application.CanStreamedLevelBeLoaded(GameplayScene))
        {
            Debug.LogError($"Scene '{GameplayScene}' is missing from the build.", this);
            return;
        }

        isLoading = true;

        SceneManager.LoadSceneAsync(GameplayScene);
    }

    public void QuitGame()
    {
        if (isLoading) return;

#if UNITY_EDITOR
        Debug.Log("Quit button pressed. Quitting is unavailable in Unity Editor.");
#elif !UNITY_WEBGL
        Application.Quit();
#endif
    }
}