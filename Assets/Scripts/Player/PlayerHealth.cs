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
    public bool IsAlive = true;
    private int CurrentHealth;
    int GameOvervirtualCameraPriorty = 20;


    private void Awake()
    {
        CurrentHealth = StartingHealth;
        AdjustShieldUI();
    }

    public void TakeDamage(int Damage)
    {
        CurrentHealth = CurrentHealth - Damage;
        AdjustShieldUI();

        if (CurrentHealth <= 0)
        {
            GameOver();
        }
    }

    private void GameOver()
    {
        IsAlive = false;
        WeaponCamera.parent = null;
        GameOvervirtualCamera.Priority = GameOvervirtualCameraPriorty;
        StarterAssetsInputs inputs = FindFirstObjectByType<StarterAssetsInputs>();
        inputs.SetCursorState(false);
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
