using StarterAssets;
using UnityEngine;


public class PlayerGameplayController : MonoBehaviour
{
    [SerializeField] private GameManager gameManager;

    private FirstPersonController firstPersonController;
    private StarterAssetsInputs starterAssetsInputs;
    private ActiveWeapon activeWeapon;

    private void Awake()
    {
        firstPersonController = GetComponent<FirstPersonController>();
        starterAssetsInputs = GetComponent<StarterAssetsInputs>();
        activeWeapon = GetComponentInChildren<ActiveWeapon>(true);

        if (gameManager == null)
        {
            Debug.LogError("GameManager is missing on PlayerGameplayController.", this);
            enabled = false;
            return;
        }

        if (firstPersonController == null || starterAssetsInputs == null || activeWeapon == null)
        {
            Debug.LogError("Player gameplay dependencies are missing.", this);
        }
    }

    private void OnEnable()
    {
        if (gameManager != null)
        {
            gameManager.GameEnded += DisableGameplay;
        }
    }

    private void OnDisable()
    {
        if (gameManager != null)
        {
            gameManager.GameEnded -= DisableGameplay;
        }
    }

    private void DisableGameplay()
    {
        if (activeWeapon != null)
        {
            activeWeapon.DisableWeapon();
        }

        if (firstPersonController != null)
        {
            firstPersonController.enabled = false;
        }

        if (starterAssetsInputs != null)
        {
            starterAssetsInputs.cursorLocked = false;
            starterAssetsInputs.SetCursorState(false);
        }

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
    }
}

