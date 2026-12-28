using UnityEngine;
using Unity.Cinemachine;

public class Weapon : MonoBehaviour
{
    public static event System.Action HitConfirmed;
    [SerializeField] public ParticleSystem MuzzleFlash;
    [SerializeField] LayerMask layerMask;

    private Camera mainCamera;

    CinemachineImpulseSource impulseSource;

    void Awake()
    {
        impulseSource = GetComponent<CinemachineImpulseSource>();
        mainCamera = Camera.main;
    }


    public void Shoot(WeaponSO weaponSO)
    {
        PlayFiringEffects();

        if (mainCamera == null)
        {
            Debug.LogError("Main Camera not found.", this);
            return;
        }

        Transform cameraTransform = mainCamera.transform;

        Ray ray = new Ray(cameraTransform.position, cameraTransform.forward);


        if (Physics.Raycast(ray, out RaycastHit hit, Mathf.Infinity, layerMask, QueryTriggerInteraction.Ignore))
        {
            ProcessHit(hit, weaponSO);
        }
    }

    private void PlayFiringEffects()
    {
        if (MuzzleFlash != null && MuzzleFlash.gameObject.activeInHierarchy)
        {
            MuzzleFlash.Play();
        }

        if (impulseSource != null)
        {
            impulseSource.GenerateImpulse();
        }
    }

    private void ProcessHit(RaycastHit hit, WeaponSO weaponSO)
    {
        EnemyHealth enemyHealth = hit.collider.GetComponentInParent<EnemyHealth>();

        if (enemyHealth != null && enemyHealth.TryTakeDamage(weaponSO.Damage))

        {
            HitConfirmed?.Invoke();
        }

        if (weaponSO.HitVFXprefab != null)
        {
            Instantiate(weaponSO.HitVFXprefab, hit.point, Quaternion.identity);
        }
    }
}
