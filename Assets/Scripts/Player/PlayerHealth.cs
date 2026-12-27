using System;
using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    [Range(1, 10)]
    [SerializeField] int StartingHealth = 5;
    [SerializeField] private GameManager gameManager;

    public bool IsAlive { get; private set; } = true;
    public int CurrentHealth { get; private set; }
    public event Action<int> HealthChanged;

    private void Awake()
    {
        CurrentHealth = StartingHealth;

        if (gameManager == null)
        {
            Debug.LogError("GameManager is missing on PlayerHealth.", this);
        }
    }


    public void TakeDamage(int Damage)
    {
        if (gameManager == null) return;

        if (!IsAlive || Damage <= 0 || gameManager.State != GameManager.GameState.Playing)
        {
            return;
        }

        CurrentHealth = Mathf.Max(0, CurrentHealth - Damage);
        HealthChanged?.Invoke(CurrentHealth);

        if (CurrentHealth == 0)
        {
            IsAlive = false;
            gameManager.ReportPlayerDeath(this);
        }

        HealthChanged?.Invoke(CurrentHealth);
    }
}
