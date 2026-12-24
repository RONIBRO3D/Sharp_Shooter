using UnityEngine;
using UnityEngine.AI;   

public class Robot : MonoBehaviour
{
    [SerializeField] private Transform playerTarget;
    NavMeshAgent agent;
    EnemyHealth enemyHealth;
   

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        enemyHealth = GetComponent<EnemyHealth>();

    }
    public void Initialize(Transform target)
    {
        playerTarget = target;
    }

    private void Start()
    {
        if (playerTarget == null)
        {
            Debug.LogError("Robot has no player target assigned.", this);
            enabled = false;
        }
    }
    private void Update()
    {
        if (playerTarget == null) return;
        agent.SetDestination(playerTarget.position);
    }
    private void OnTriggerEnter(Collider other)
    {
        if(other.gameObject.CompareTag("Player"))
        {
            enemyHealth.SelfDistruct();
        }
    }
}
