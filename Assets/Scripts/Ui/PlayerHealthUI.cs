using UnityEngine;
using UnityEngine.UI;

public class PlayerHealthUI : MonoBehaviour
{
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private Image[] shieldBars;

    private void OnEnable()
    {
        if (playerHealth == null)
        {
            Debug.LogError("PlayerHealth reference is missing.", this);
            enabled = false;
            return;
        }
        playerHealth.HealthChanged += UpdateShieldUI;
        UpdateShieldUI(playerHealth.CurrentHealth);
    }

    private void Start()
    {
        UpdateShieldUI(playerHealth.CurrentHealth);
    }

    private void OnDisable()
    {
        if (playerHealth != null)
        {
            playerHealth.HealthChanged -= UpdateShieldUI;
        }
    }

    private void UpdateShieldUI(int currentHealth)
    {
        if (shieldBars == null || shieldBars.Length == 0) return;

        for (int i = 0; i < shieldBars.Length; i++)
        {
            if (shieldBars[i] == null) continue;

            shieldBars[i].enabled = i < currentHealth;
        }
    }
}