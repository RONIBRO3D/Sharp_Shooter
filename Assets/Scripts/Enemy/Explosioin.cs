using UnityEngine;

public class Explosioin : MonoBehaviour
{
    [SerializeField] float radius = 2f;
    [SerializeField] int damage = 3;
    PlayerHealth playerHealth;

    void Start()
    {
        Explode();
       
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, radius);
    }

    void Explode()
    {
        Collider[] hitColliders = Physics.OverlapSphere(transform.position, radius);

        foreach (Collider hitCollider in hitColliders)
        {
            playerHealth = hitCollider.GetComponent<PlayerHealth>();

            if (!playerHealth) continue;
            playerHealth.TakeDamage(damage);
        }
        
    }
}
