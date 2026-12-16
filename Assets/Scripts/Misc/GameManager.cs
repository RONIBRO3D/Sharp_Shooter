using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class GameManager : MonoBehaviour
{
    [SerializeField] TMP_Text EnemiesLeftText;
    [SerializeField] GameObject YouWinText;

    int EnemiesLeft = 0;
    const string ENEMIES_LEFT_String = "Enemies Left: ";
    public void AdjustEnemiesLeft(int amount)
    {

        EnemiesLeft += amount;
        EnemiesLeftText.text = ENEMIES_LEFT_String + EnemiesLeft.ToString();

        if (EnemiesLeft <= 0)
        {
            YouWinText.SetActive(true);
        }
    }

    public void RestartLevelButton()
    {
        int currentSceneIndex = SceneManager.GetActiveScene().buildIndex;
        SceneManager.LoadScene(currentSceneIndex);
    }

    public void QuitGameButton()
    {
        Debug.LogWarning("This does not work in the Unity editor! You JackAss");
        Application.Quit();
    }
}
