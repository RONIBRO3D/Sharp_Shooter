using UnityEngine.Serialization;
using UnityEngine;

public class EnemyHealth : MonoBehaviour
{
    [FormerlySerializedAs("RobotExplosionVFX")]
    [SerializeField] private GameObject robotExplosionVFX;

    [FormerlySerializedAs("StartingHealth")]
    [SerializeField] private int startingHealth = 3;
    [Header("Scene References")]
    [SerializeField] private GameManager sceneGameManager;

    internal GameManager Manager { get; private set; }

    [Header("Destruction Audio")]
    [SerializeField] private AudioClip destructionSound;

    [Range(0f, 1f)]
    [SerializeField] private float destructionVolume = 0.8f;

    private int currentHealth;
    private bool isDead = false;

    private void Awake()
    {
        currentHealth = startingHealth;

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

    public void TakeDamage(int damage)
    {
        TryTakeDamage(damage);
    }

    public bool TryTakeDamage(int damage)
    {
        if (isDead || damage <= 0) return false;

        currentHealth -= damage;

        if (currentHealth <= 0)
        {
            Die();
        }

        return true;
    }


    public void SelfDestruct()
    {
        Die();
    }

    private void Die()
    {
        if (isDead) return;
        isDead = true;
        currentHealth = 0;

        if (Manager != null)
        {
            Manager.AdjustEnemiesLeft(-1);
        }

        PlayDestructionSound();

        if (robotExplosionVFX != null)
        {
            Instantiate(robotExplosionVFX, transform.position, Quaternion.identity);
        }
        else
        {
            Debug.LogError("Explosion VFX prefab is missing.", this);
        }

        Destroy(gameObject);
    }

    private void PlayDestructionSound()
    {
        if (destructionSound == null) return;
        AudioSource.PlayClipAtPoint(destructionSound, transform.position, destructionVolume);
    }
}
