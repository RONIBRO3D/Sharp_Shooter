using UnityEngine;

public class Explosion : MonoBehaviour
{
    [SerializeField] float radius = 2f;
    [SerializeField] int damage = 3;

    void Start()
    {
        Explode();
       
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, radius);
    }

    private void Explode()
    {
        if (radius <= 0f || damage <= 0)
        {
            Debug.LogWarning("Explosion radius and damage must be positive.", this);
            return;
        }

        Collider[] hitColliders = Physics.OverlapSphere(transform.position, radius);

        foreach (Collider hitCollider in hitColliders)
        {
            if (hitCollider == null) continue;

            PlayerHealth playerHealth = hitCollider.GetComponentInParent<PlayerHealth>();

            if (playerHealth == null) continue;

            playerHealth.TakeDamage(damage);
            return;
        }
    }
}
