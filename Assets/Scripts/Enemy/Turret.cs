using UnityEngine.Serialization;
using System.Collections;
using UnityEngine;

public class Turret : MonoBehaviour
{
    [FormerlySerializedAs("TurretHead")]
    [SerializeField] private Transform turretHead;
    [FormerlySerializedAs("PlayerTargetPoint")]
    [SerializeField] private Transform playerTargetPoint;

    [FormerlySerializedAs("ProjectileSpawnPoint")]
    [SerializeField] private Transform projectileSpawnPoint;

    [FormerlySerializedAs("ProjectilePrefab")]
    [SerializeField] private GameObject projectilePrefab;

    [FormerlySerializedAs("FireRate")]
    [SerializeField] private float fireRate = 4f;

    [FormerlySerializedAs("ProjectileDamage")]
    [SerializeField] private int projectileDamage = 10;
    [SerializeField] private PlayerHealth player;

    private void Awake()
    {
        if (player == null || playerTargetPoint == null)
        {
            Debug.LogError("Turret is missing player references.", this);
            enabled = false;
            return;
        }

        if (turretHead == null || projectileSpawnPoint == null)
        {
            Debug.LogError("Turret is missing its head or projectile spawn point.", this);
            enabled = false;
            return;
        }

        if (projectilePrefab == null || !projectilePrefab.TryGetComponent<Projectile>(out _) || !projectilePrefab.TryGetComponent<Rigidbody>(out _))
        {
            Debug.LogError("Projectile prefab requires Projectile and Rigidbody components.", this);
            enabled = false;
            return;
        }

        if (fireRate <= 0f)
        {
            Debug.LogError("Turret fire rate must be greater than zero.", this);
            enabled = false;
            return;
        }

        StartCoroutine(FireRoutine());
    }

    private void Update()
    {
        if (player != null && player.IsAlive && playerTargetPoint != null)
        {
            turretHead.LookAt(playerTargetPoint);
        }
    }

    IEnumerator FireRoutine()
    {
        while (player != null && player.IsAlive && playerTargetPoint != null)
        {
            Projectile projectile = Instantiate(projectilePrefab, projectileSpawnPoint.position, Quaternion.LookRotation
                (playerTargetPoint.position - projectileSpawnPoint.position)).GetComponent<Projectile>();

            projectile.Init(projectileDamage);

            yield return new WaitForSeconds(fireRate);
        }
    }
}
