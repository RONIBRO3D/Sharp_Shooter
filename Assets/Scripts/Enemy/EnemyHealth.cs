using Unity.VisualScripting;
using UnityEngine;

public class EnemyHealth : MonoBehaviour
{
    [SerializeField] GameObject RobotExplosionVFX;
    [SerializeField] int StartingHealth = 3;
    private int CurrentHealth;
    GameManager gameManager;

    private void Awake()
    {
        CurrentHealth = StartingHealth;
        gameManager = FindFirstObjectByType<GameManager>();
        gameManager.AdjustEnemiesLeft(1);
    }

    public void TakeDamage(int Damage)
    {
        CurrentHealth = CurrentHealth - Damage;

         if (CurrentHealth <= 0)
        {
           SelfDistruct();
           gameManager.AdjustEnemiesLeft(-1);
        }
    }


    public void SelfDistruct()
    {
        Instantiate(RobotExplosionVFX, transform.position, Quaternion.identity);
        Destroy(gameObject);
    }
}
