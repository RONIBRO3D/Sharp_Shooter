using System.Collections;
using Unity.Mathematics;
using UnityEngine;

public class Turrent : MonoBehaviour
{
    [SerializeField] Transform TurrentHead;
    [SerializeField] Transform PlayerTargetPoint;
    [SerializeField] Transform ProjectileSpawnPoint;
    [SerializeField] GameObject ProjectilePrefab;
    [SerializeField] float FireRate = 4f;
    [SerializeField] int ProjectileDamage = 10;
    [SerializeField] private PlayerHealth player;

    private void Awake()
    {
        if (player == null)
        {
            Debug.LogError("PlayerHealth is missing on Turrent.", this);
            enabled = false;
            return;
        }

        StartCoroutine(FireRoutine());
    }

    private void Update()
    {
        if (player != null && player.IsAlive == true && PlayerTargetPoint != null)
        {
            TurrentHead.LookAt(PlayerTargetPoint);
        }
       
    }

    IEnumerator FireRoutine()
    {
        while (player != null && player.IsAlive == true && PlayerTargetPoint != null)
        {
            Projectile projectile = Instantiate(ProjectilePrefab, ProjectileSpawnPoint.position, Quaternion.LookRotation(PlayerTargetPoint.position - ProjectileSpawnPoint.position)).GetComponent<Projectile>();
            projectile.Init(ProjectileDamage);
            yield return new WaitForSeconds(FireRate);
        }
    }
}
