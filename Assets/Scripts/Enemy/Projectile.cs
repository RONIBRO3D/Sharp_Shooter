using UnityEngine;
[RequireComponent(typeof(Rigidbody))]
public class Projectile : MonoBehaviour
{
    [SerializeField] GameObject ProjectileExplosionHitVFX;
    [SerializeField] float Speed = 10f;
    [SerializeField, Min(0.1f)]
    private float lifetimeSeconds = 10f;

    private bool hasImpacted;
    int Damage;
    Rigidbody rb;
   


    void Awake()
    {
        rb = GetComponent<Rigidbody>();
       
    }
    private void Start()
    {
        if (rb == null)
        {
            Debug.LogError("Projectile is missing a Rigidbody.", this);
            Destroy(gameObject);
            return;
        }

        Destroy(gameObject, lifetimeSeconds);
        rb.linearVelocity = transform.forward * Speed;
    }
    
    public void Init(int damage)
    {
        this.Damage = damage;
    }


    private void OnCollisionEnter(Collision collision)
    {
        if (hasImpacted) return;

        hasImpacted = true;
        Destroy(gameObject);
        PlayerHealth playerHealth = collision.collider.GetComponentInParent<PlayerHealth>();

        if (playerHealth != null)
        {
            playerHealth.TakeDamage(Damage);
        }

        if (ProjectileExplosionHitVFX != null)
        {
            Instantiate(ProjectileExplosionHitVFX, transform.position, Quaternion.identity);
        }
    }

}
