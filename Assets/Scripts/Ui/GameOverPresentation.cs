using UnityEngine;
using Unity.Cinemachine;

public class GameOverPresentation : MonoBehaviour
{
    [SerializeField] private CinemachineCamera gameOverCamera;
    [SerializeField] private Transform weaponCamera;
    [SerializeField] private GameObject gameOverContainer;

    [SerializeField] private int cameraPriority = 20;

    public void Show()
    {
        if (weaponCamera != null)
        {
            weaponCamera.SetParent(null, true);
        }
        else
        {
            Debug.LogWarning("Weapon camera is missing.", this);
        }

        if (gameOverCamera != null)
        {
            gameOverCamera.Priority = cameraPriority;
        }
        else
        {
            Debug.LogWarning("Game Over camera is missing.", this);
        }

        if (gameOverContainer != null)
        {
            gameOverContainer.SetActive(true);
        }
        else
        {
            Debug.LogError("Game Over container is missing.", this);
        }
    }
}