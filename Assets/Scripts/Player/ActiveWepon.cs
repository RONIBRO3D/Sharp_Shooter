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
    [SerializeField] AudioSource weaponAudioSource;

    int CurrentAmmo;
    const string ShootAnimation = "Shoot";
    float DefaultFOV;
    float DefaultWeaponFOV;
    bool isZoomed;
    float TimeSinceLastShot;
    bool wasFiringAutomatically;
    float DefaultRotationSpeed;
    WeaponSO CurrentWeaponSO;

    StarterAssetsInputs starterAssetsInputs;
    EnemyHealth enemyHealth;
    Weapon CurrentWeapon;
    Animator animator;
    FirstPersonController firstPersonController;



    private void Awake()
    {
        starterAssetsInputs = GetComponentInParent<StarterAssetsInputs>();
        firstPersonController = GetComponentInParent<FirstPersonController>();
        animator = GetComponent<Animator>();
        DefaultFOV = PlayerFollowCamera.m_Lens.FieldOfView;
        DefaultWeaponFOV = WeaponCamera.fieldOfView;
        DefaultRotationSpeed = firstPersonController.RotationSpeed;
    }
    void Start()
    {
        SwitchWeapon(StartingWeapon);
    }

    void Update()
    {
        HandleShoot();
        HandleZoom();
    }

    public void AdjustAmmo(int Amount)
    {
        SetAmmo(CurrentAmmo + Amount);
    }

    private void SetAmmo(int amount)
    {
        CurrentAmmo = Mathf.Clamp(amount, 0, CurrentWeaponSO.MagazineSize);
        UpdateAmmoUI();
    }

    private void UpdateAmmoUI()
    {
        AmmoText.text = CurrentAmmo.ToString("D2");
    }


    public void SwitchWeapon(WeaponSO weaponSO)
    {
        if (CurrentWeapon)
        {
            SetZoom(false);
            Destroy(CurrentWeapon.gameObject);
        }

        Weapon newWeapon = Instantiate(weaponSO.WeaponPrefab, transform).GetComponentInChildren<Weapon>();
        CurrentWeapon = newWeapon;
        this.CurrentWeaponSO = weaponSO;
        wasFiringAutomatically = false;
        SetAmmo(CurrentWeaponSO.MagazineSize);
    }

    private void HandleShoot()
    {
        TimeSinceLastShot += Time.deltaTime;
        bool wantsToShoot = starterAssetsInputs.shoot;
        bool isAutomatic = CurrentWeaponSO.IsAutomatic;

        if (!wantsToShoot)
        {
            wasFiringAutomatically = false;
            return;
        }

        if (CurrentAmmo <= 0)
        {
            wasFiringAutomatically = false;
        }

        if (CanFire())
        {
            FireWeapon();
        }

        if (!isAutomatic)
        {
            starterAssetsInputs.ShootInput(false);
        }
    }

    private bool CanFire()
    {
        return CurrentAmmo > 0 && TimeSinceLastShot >= CurrentWeaponSO.FireRate;

    }

    private void FireWeapon()
    {
        CurrentWeapon.Shoot(CurrentWeaponSO);
        PlayFireSound();
        animator.Play(ShootAnimation, 0, 0.0f);
        AdjustAmmo(-1);
        float fireInterval = CurrentWeaponSO.FireRate;

        if (wasFiringAutomatically && CurrentWeaponSO.IsAutomatic && fireInterval > 0f)
        {
            TimeSinceLastShot %= fireInterval;
        }
        else
        {
            TimeSinceLastShot = 0f;
        }
        wasFiringAutomatically = CurrentWeaponSO.IsAutomatic && CurrentAmmo > 0;
    }

    private void PlayFireSound()
    {
        if (weaponAudioSource == null || CurrentWeaponSO == null || CurrentWeaponSO.FireSound == null)
        {
            return;
        }
        weaponAudioSource.PlayOneShot(CurrentWeaponSO.FireSound, CurrentWeaponSO.FireVolume);
    }

    private void HandleZoom()
    {
        bool shouldZoom = CurrentWeaponSO.CanZoom && starterAssetsInputs.zoom;
        SetZoom(shouldZoom);
    }

    private void SetZoom(bool zoom)
    {
        if (isZoomed == zoom) return;

        isZoomed = zoom;

        ZoomVignette.SetActive(zoom);
        CurrentWeapon.MuzzleFlash.gameObject.SetActive(!zoom);
        PlayerFollowCamera.m_Lens.FieldOfView = zoom ? CurrentWeaponSO.ZoomAmount : DefaultFOV;
        WeaponCamera.fieldOfView = zoom ? CurrentWeaponSO.ZoomAmount : DefaultWeaponFOV;
        firstPersonController.ChangeRotationSpeed(zoom ? CurrentWeaponSO.ZoomRotationSpeed : DefaultRotationSpeed);
    }

    public void DisableWeapon()
    {
        SetZoom(false);

        wasFiringAutomatically = false;

        starterAssetsInputs.ShootInput(false);
        starterAssetsInputs.ZoomInput(false);

        enabled = false;
    }
}
