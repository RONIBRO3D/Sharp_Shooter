using Unity.VisualScripting;
using UnityEngine;

public class EnemyHealth : MonoBehaviour
{
    [SerializeField] GameObject RobotExplosionVFX;
    [SerializeField] int StartingHealth = 3;
    [Header("Scene References")]
    [SerializeField] private GameManager sceneGameManager;

    internal GameManager Manager { get; private set; }

    [Header("Destruction Audio")]
    [SerializeField] private AudioClip destructionSound;

    [Range(0f, 1f)]
    [SerializeField] private float destructionVolume = 0.8f;

    private int CurrentHealth;
    private bool isDead = false;

    private void Awake()
    {
        CurrentHealth = StartingHealth;

        if (sceneGameManager != null)
        {
            RegisterWith(sceneGameManager);
        }
    }

    internal void RegisterWith(GameManager manager)
    {
        if (manager == null || Manager != null || isDead)
        {
            return;
        }

        Manager = manager;
        Manager.AdjustEnemiesLeft(1);
    }

    private void Start()
    {
        if (Manager == null)
        {
            Debug.LogError("EnemyHealth has no GameManager assigned.", this);
        }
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

        if (Manager != null)
        {
            Manager.AdjustEnemiesLeft(-1);
        }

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
