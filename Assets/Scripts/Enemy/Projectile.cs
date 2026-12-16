using UnityEngine;

public class Projectile : MonoBehaviour
{
    [SerializeField] GameObject ProjectileExplosionHitVFX;
    [SerializeField] float Speed = 10f;
    int Damage;
    Rigidbody rb;
   


    void Awake()
    {
        rb = GetComponent<Rigidbody>();
       
    }
    void Start()
    {
        rb.linearVelocity = transform.forward * Speed;
    }

    public void Init(int damage)
    {
        this.Damage = damage;
    }


    private void OnCollisionEnter(Collision collision)
    {
        PlayerHealth playerHealth = collision.gameObject.GetComponentInParent<PlayerHealth>();
        playerHealth?.TakeDamage(Damage);
        Instantiate(ProjectileExplosionHitVFX, transform.position, Quaternion.identity);
        Destroy(gameObject);
    }

}
