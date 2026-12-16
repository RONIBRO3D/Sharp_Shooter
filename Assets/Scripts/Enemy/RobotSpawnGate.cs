using UnityEngine;
using System.Collections;

public class RobotSpawnGate : MonoBehaviour
{
    [SerializeField] GameObject EnemyPrefab;
    [SerializeField] float RobotSpawnInterval = 5f;
    [SerializeField] Transform SpawnPoint;
    PlayerHealth playerHealth;


    private void Awake()
    {
        playerHealth = FindFirstObjectByType<PlayerHealth>();
    }

    void Start()
    {
        StartCoroutine(EnemySpwanCorutine());
    }

    IEnumerator EnemySpwanCorutine()
    {
        while (playerHealth != null && playerHealth.IsAlive == true)
        {
            SpawnEnemy();
            yield return new WaitForSeconds(RobotSpawnInterval);
        }
    }

    void SpawnEnemy()
    {
        Instantiate(EnemyPrefab, SpawnPoint.position, SpawnPoint.rotation);
    }
}
