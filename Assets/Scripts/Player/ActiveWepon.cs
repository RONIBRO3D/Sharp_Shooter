using StarterAssets;
using TMPro;
using Unity.Cinemachine;
using UnityEngine;

public class ActiveWepon : MonoBehaviour
{
    [SerializeField] WeaponSO StartingWeapon;
    [SerializeField] GameObject ZoomVignette;
    [SerializeField] CinemachineVirtualCamera PlayerFollowCamera;
    [SerializeField] Camera WeaponCamera;
    [SerializeField] TMP_Text AmmoText;
    WeaponSO CurrentWeaponSO;
    StarterAssetsInputs starterAssetsInputs;
    EnemyHealth enemyHealth;
    Weapon CurrentWeapon;
    Animator animator;
    FirstPersonController firstPersonController;
    int CurrentAmmo;
    const string ShootAnimation = "Shoot";

    float DefaultFOV;
    float TimeSinceLastShot;
    float DefaultRotationSpeed;


    private void Awake()
    {
        starterAssetsInputs = GetComponentInParent<StarterAssetsInputs>();
        firstPersonController = GetComponentInParent<FirstPersonController>();
        animator = GetComponent<Animator>();
        DefaultFOV = PlayerFollowCamera.m_Lens.FieldOfView;
        DefaultRotationSpeed = firstPersonController.RotationSpeed;
    }
    void Start()
    {
        SwitchWeapon(StartingWeapon);
        AdjustAmmo(CurrentWeaponSO.MagazineSize);
    }

    void Update()
    {
        
        HandleShoot();
        HandleZoom();
    }

    public void AdjustAmmo(int Amount)
    {
        CurrentAmmo += Amount;

        if (CurrentAmmo > CurrentWeaponSO.MagazineSize)
        {
            CurrentAmmo = CurrentWeaponSO.MagazineSize;
        }
        AmmoText.text = CurrentAmmo.ToString("D2");
    }


    public void SwitchWeapon(WeaponSO weaponSO)
    {
        if (CurrentWeapon)
        {
            Destroy(CurrentWeapon.gameObject);
        }

        Weapon newWeapon = Instantiate(weaponSO.WeaponPrefab, transform).GetComponentInChildren<Weapon>();
        CurrentWeapon = newWeapon;
        this.CurrentWeaponSO = weaponSO;
        AdjustAmmo(CurrentWeaponSO.MagazineSize);
    }

    private void HandleShoot()
    {
        TimeSinceLastShot += Time.deltaTime;

        if (!starterAssetsInputs.shoot) return;

        if (TimeSinceLastShot >= CurrentWeaponSO.FireRate && CurrentAmmo > 0)
        {
            CurrentWeapon.Shoot(CurrentWeaponSO);
            animator.Play(ShootAnimation, 0, 0.0f);
            TimeSinceLastShot = 0f;
            AdjustAmmo(-1);

        }

        if (!CurrentWeaponSO.IsAutomatic)
        {
            starterAssetsInputs.ShootInput(false);
        }
       
    }

    void HandleZoom()
    {

        if (!CurrentWeaponSO.CanZoom) return;

        if (starterAssetsInputs.zoom)
        {
            ZoomVignette.SetActive(true);
            CurrentWeapon.MuzzleFlash.gameObject.SetActive(false);
            PlayerFollowCamera.m_Lens.FieldOfView = CurrentWeaponSO.ZoomAmount;
            WeaponCamera.fieldOfView = CurrentWeaponSO.ZoomAmount;
            firstPersonController.ChangeRotationSpeed(CurrentWeaponSO.ZoomRotationSpeed);
            
        }
        else
        {
            ZoomVignette.SetActive(false);
            CurrentWeapon.MuzzleFlash.gameObject.SetActive(true);
            PlayerFollowCamera.m_Lens.FieldOfView = DefaultFOV;
            WeaponCamera.fieldOfView = DefaultFOV;  
            firstPersonController.ChangeRotationSpeed(DefaultRotationSpeed);
        }
    }
  
}
