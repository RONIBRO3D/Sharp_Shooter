using StarterAssets;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.UI;

public class PlayerHealth : MonoBehaviour
{
    [Range(1, 10)]
    [SerializeField] int StartingHealth = 5;
    [SerializeField] CinemachineCamera GameOvervirtualCamera;
    [SerializeField] Transform WeaponCamera;
    [SerializeField] Image[] ShieldBars;
    [SerializeField] GameObject GameOverContainer;
    [SerializeField] private GameManager gameManager;
    public bool IsAlive = true;
    private int CurrentHealth;
    int GameOvervirtualCameraPriorty = 20;
    private FirstPersonController firstPersonController;
    private StarterAssetsInputs starterAssetsInputs;
    private ActiveWepon activeWeapon;


    private void Awake()
    {
        firstPersonController = GetComponent<FirstPersonController>();
        starterAssetsInputs = GetComponent<StarterAssetsInputs>();
        activeWeapon = GetComponentInChildren<ActiveWepon>();

        CurrentHealth = StartingHealth;
        AdjustShieldUI();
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

    public void TakeDamage(int Damage)
    {
        if (!IsAlive || gameManager.State != GameManager.GameState.Playing)
            return;

        CurrentHealth = CurrentHealth - Damage;
        AdjustShieldUI();

        if (CurrentHealth <= 0)
        {
            IsAlive = false;
            gameManager.ReportPlayerDeath(this);
        }
    }

    internal void GameOver()
    {
        WeaponCamera.parent = null;
        GameOvervirtualCamera.Priority = GameOvervirtualCameraPriorty;
        GameOverContainer.SetActive(true);
        Destroy(this.gameObject);
    }

    void AdjustShieldUI()
    {
        for (int i = 0; i < ShieldBars.Length; i++)
        {
            if (i < CurrentHealth)
            {
                ShieldBars[i].enabled = true;
            }
            else
            {
                ShieldBars[i].enabled = false;
            }
        }
    }
}
