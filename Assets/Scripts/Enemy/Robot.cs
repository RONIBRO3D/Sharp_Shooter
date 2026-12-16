using StarterAssets;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.AI;   

public class Robot : MonoBehaviour
{
    NavMeshAgent agent;
    FirstPersonController player;
    EnemyHealth enemyHealth;
   

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        enemyHealth = GetComponent<EnemyHealth>();

    }   
    void Start()
    {
        player = FindFirstObjectByType<FirstPersonController>();
    }
    void Update()
    {
        if(!player) return;
        agent.SetDestination(player.transform.position);
    }

    private void OnTriggerEnter(Collider other)
    {
        if(other.gameObject.CompareTag("Player"))
        {
            enemyHealth.SelfDistruct();
        }
    }
}
