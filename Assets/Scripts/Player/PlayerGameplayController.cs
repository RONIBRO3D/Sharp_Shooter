using StarterAssets;
using UnityEngine;


public class PlayerGameplayController : MonoBehaviour
{
    [SerializeField] private GameManager gameManager;

    private FirstPersonController firstPersonController;
    private StarterAssetsInputs starterAssetsInputs;
    private ActiveWepon activeWeapon;

    private void Awake()
    {
        firstPersonController = GetComponent<FirstPersonController>();
        starterAssetsInputs = GetComponent<StarterAssetsInputs>();
        activeWeapon = GetComponentInChildren<ActiveWepon>(true);

        if (gameManager == null || activeWeapon == null)
        {
            Debug.LogError(
                "Player gameplay dependencies are missing.", this);

            enabled = false;
        }
    }

    private void OnEnable()
    {
        gameManager.GameEnded += DisableGameplay;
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
        activeWeapon.DisableWeapon();

        firstPersonController.enabled = false;

        starterAssetsInputs.cursorLocked = false;
        starterAssetsInputs.SetCursorState(false);

        Cursor.visible = true;
    }
}

