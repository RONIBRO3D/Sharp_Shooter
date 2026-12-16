using UnityEngine;
using StarterAssets;
using Unity.Cinemachine;

public class Weapon : MonoBehaviour
{
    [SerializeField] public ParticleSystem MuzzleFlash;
    [SerializeField] LayerMask layerMask;
    CinemachineImpulseSource impulseSource;

    void Awake()
    {
        impulseSource = GetComponent<CinemachineImpulseSource>();
    }
    

    public void Shoot(WeaponSO weaponSO)
    {

        RaycastHit Hit;

        MuzzleFlash.Play();
       
        impulseSource?.GenerateImpulse();

        if (Physics.Raycast(Camera.main.transform.position, Camera.main.transform.forward, out Hit, Mathf.Infinity, layerMask, QueryTriggerInteraction.Ignore))
        {
            Instantiate(weaponSO.HitVFXprefab, Hit.point, Quaternion.identity);
            EnemyHealth enemyHealth = Hit.collider.GetComponentInParent<EnemyHealth>();
            enemyHealth?.TakeDamage(weaponSO.Damage);
        }
    }
}
