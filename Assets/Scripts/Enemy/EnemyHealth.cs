using Unity.VisualScripting;
using UnityEngine;

public class EnemyHealth : MonoBehaviour
{
    [SerializeField] GameObject RobotExplosionVFX;
    [SerializeField] int StartingHealth = 3;
    private int CurrentHealth;
    private bool isDead = false;
    [Header("Destruction Audio")]
    [SerializeField] private AudioClip destructionSound;

    [Range(0f, 1f)]
    [SerializeField] private float destructionVolume = 0.8f;

    private GameManager gameManager;

    private void Awake()
    {
        CurrentHealth = StartingHealth;
        gameManager = FindFirstObjectByType<GameManager>();
        gameManager.AdjustEnemiesLeft(1);
    }

    public void TakeDamage(int Damage)
    {
        if (isDead || Damage <= 0) return;

        CurrentHealth -= Damage;

        if (CurrentHealth <= 0)
        {
            Die();
        }
    }


    public void SelfDistruct()
    {
        Die();
    }

    private void Die()
    {
        if (isDead) return;
        isDead = true;
        CurrentHealth = 0;
        gameManager.AdjustEnemiesLeft(-1);
        PlayDestructionSound();
        Instantiate(RobotExplosionVFX, transform.position, Quaternion.identity);
        Destroy(gameObject);
    }

    private void PlayDestructionSound()
    {
        if (destructionSound == null) return;
        AudioSource.PlayClipAtPoint(destructionSound, transform.position, destructionVolume);
    }
}
