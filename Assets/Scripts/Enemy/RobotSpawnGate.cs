using UnityEngine;
using System.Collections;

public class RobotSpawnGate : MonoBehaviour
{
    [SerializeField] GameObject EnemyPrefab;
    [SerializeField] float RobotSpawnInterval = 5f;
    [SerializeField] Transform SpawnPoint;
    [SerializeField] private PlayerHealth playerHealth;

    private EnemyHealth gateHealth;

    private void Start()
    {
        if (playerHealth == null)
        {
            Debug.LogError("PlayerHealth is missing on RobotSpawnGate.", this);
            enabled = false;
            return;
        }

    
        if (EnemyPrefab == null || SpawnPoint == null || EnemyPrefab.GetComponentInChildren<Robot>(true) == null)
        {
            Debug.LogError("Spawn gate requires a spawn point and a prefab containing Robot.", this);
            enabled = false;
            return;
        }
  
        if (!TryGetComponent(out gateHealth) || gateHealth.Manager == null)
        {
            Debug.LogError("Spawn gate requires a registered EnemyHealth component.", this);
            enabled = false;
            return;
        }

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

    private void SpawnEnemy()
    {
        GameObject spawnedEnemy = Instantiate(EnemyPrefab, SpawnPoint.position, SpawnPoint.rotation);
        Robot robot = spawnedEnemy.GetComponentInChildren<Robot>(true);
        EnemyHealth robotHealth = robot.GetComponent<EnemyHealth>();

        robotHealth.RegisterWith(gateHealth.Manager);
        robot.Initialize(playerHealth.transform);
    
    }
}
