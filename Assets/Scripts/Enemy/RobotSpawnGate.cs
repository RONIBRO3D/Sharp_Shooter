using UnityEngine.AI;
using UnityEngine.Serialization;
using UnityEngine;
using System.Collections;

public class RobotSpawnGate : MonoBehaviour
{
    [FormerlySerializedAs("EnemyPrefab")]
    [SerializeField] private GameObject enemyPrefab;

    [FormerlySerializedAs("RobotSpawnInterval")]
    [SerializeField] private float robotSpawnInterval = 5f;

    [FormerlySerializedAs("SpawnPoint")]
    [SerializeField] private Transform spawnPoint;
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

        if (enemyPrefab == null || !enemyPrefab.activeSelf || spawnPoint == null)
        {
            Debug.LogError("Enemy prefab is missing, inactive, or spawn point is missing.", this);
            enabled = false;
            return;
        }

        Robot prefabRobot = enemyPrefab.GetComponentInChildren<Robot>(true);

        if (prefabRobot == null || !prefabRobot.TryGetComponent<EnemyHealth>(out _) || !prefabRobot.TryGetComponent<NavMeshAgent>(out _))
        {
            Debug.LogError("Enemy prefab requires Robot, EnemyHealth and NavMeshAgent on the same GameObject.", this);
            enabled = false;
            return;
        }

        if (!TryGetComponent(out gateHealth) || gateHealth.Manager == null)
        {
            Debug.LogError("Spawn gate requires a registered EnemyHealth component.", this);
            enabled = false;
            return;
        }

        StartCoroutine(SpawnEnemiesRoutine());
    }

    private IEnumerator SpawnEnemiesRoutine()
    {
        while (playerHealth != null && playerHealth.IsAlive)
        {
            if (!TrySpawnEnemy()) yield break;

            yield return new WaitForSeconds(robotSpawnInterval);
        }
    }

    private bool TrySpawnEnemy()
    {
        GameObject spawnedEnemy = Instantiate(
            enemyPrefab, spawnPoint.position, spawnPoint.rotation);

        Robot robot = spawnedEnemy.GetComponentInChildren<Robot>(true);

        if (robot == null || !robot.isActiveAndEnabled || !robot.TryGetComponent(out EnemyHealth robotHealth) ||
            !robotHealth.isActiveAndEnabled || !robot.TryGetComponent(out NavMeshAgent agent) ||
            !agent.isActiveAndEnabled)
        {
            Debug.LogError("Spawned robot has inactive or missing components.", this);
            Destroy(spawnedEnemy);
            return false;
        }

        robotHealth.RegisterWith(gateHealth.Manager);
        robot.Initialize(playerHealth.transform);

        return true;
    }
}
