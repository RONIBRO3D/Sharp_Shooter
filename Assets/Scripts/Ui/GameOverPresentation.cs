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
        weaponCamera.SetParent(null, true);

        gameOverCamera.Priority = cameraPriority;

        gameOverContainer.SetActive(true);
    }
}