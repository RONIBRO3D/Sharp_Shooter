using StarterAssets;
using TMPro;
using Unity.Cinemachine;
using UnityEngine;

public class ActiveWeapon : MonoBehaviour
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
    Weapon CurrentWeapon;
    GameObject equippedWeaponRoot;
    Animator animator;
    FirstPersonController firstPersonController;



    private void Awake()
    {
        starterAssetsInputs = GetComponentInParent<StarterAssetsInputs>();
        firstPersonController = GetComponentInParent<FirstPersonController>();
        animator = GetComponent<Animator>();

        if (starterAssetsInputs == null || firstPersonController == null || PlayerFollowCamera == null || WeaponCamera == null)
        {
            Debug.LogError("ActiveWeapon is missing required dependencies.", this);
            enabled = false;
            return;
        }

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
        if (CurrentWeapon == null || CurrentWeaponSO == null) return;

        HandleShoot();
        HandleZoom();
    }

    public void AdjustAmmo(int Amount)
    {
        SetAmmo(CurrentAmmo + Amount);
    }

    public bool TryAddAmmo(int amount)
    {
        if (CurrentWeaponSO == null || amount <= 0) return false;

        int space = CurrentWeaponSO.MagazineSize - CurrentAmmo;

        if (space <= 0) return false;

        AdjustAmmo(Mathf.Min(amount, space));

        return true;
    }

    private void SetAmmo(int amount)
    {
        CurrentAmmo = Mathf.Clamp(amount, 0, CurrentWeaponSO.MagazineSize);
        UpdateAmmoUI();
    }

    private void UpdateAmmoUI()
    {
        if (AmmoText == null) return;

        AmmoText.text = CurrentAmmo.ToString("D2");
    }

    public bool TryPickUpWeapon(WeaponSO weaponSO)
    {
        return TryEquipWeapon(weaponSO, fromPickup: true);
    }

    public void SwitchWeapon(WeaponSO weaponSO)
    {
        TryEquipWeapon(weaponSO, fromPickup: false);
    }

    private bool TryEquipWeapon(WeaponSO weaponSO, bool fromPickup)
    {
        if (weaponSO == null)
        {
            Debug.LogWarning("No WeaponSO assigned.", this);
            return false;
        }

        if (weaponSO.Damage <= 0 || weaponSO.MagazineSize <= 0 || weaponSO.FireRate <= 0f || float.IsNaN(weaponSO.FireRate) || float.IsInfinity(weaponSO.FireRate))
        {
            Debug.LogWarning($"Invalid weapon stats on {weaponSO.name}.", this);
            return false;
        }

        GameObject prefab = weaponSO.WeaponPrefab;

        if (prefab == null || !prefab.activeSelf || prefab.GetComponentInChildren<Weapon>() == null)
        {
            Debug.LogWarning($"Invalid weapon prefab for {weaponSO.name}.", this);
            return false;
        }

        if (fromPickup && CurrentWeapon != null &&
            CurrentWeaponSO == weaponSO)
        {
            return TryAddAmmo(weaponSO.MagazineSize);
        }

        GameObject newRoot = Instantiate(prefab, transform);
        Weapon newWeapon = newRoot.GetComponentInChildren<Weapon>();

        if (newWeapon == null || !newWeapon.isActiveAndEnabled)
        {
            Destroy(newRoot);

            Debug.LogWarning($"No active Weapon on {prefab.name}.", this);
            return false;
        }

        SetZoom(false);

        if (equippedWeaponRoot != null)
            Destroy(equippedWeaponRoot);

        equippedWeaponRoot = newRoot;
        CurrentWeapon = newWeapon;
        CurrentWeaponSO = weaponSO;

        wasFiringAutomatically = false;
        SetAmmo(weaponSO.MagazineSize);

        return true;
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
        if (animator != null)
        {
            animator.Play(ShootAnimation, 0, 0.0f);
        }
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

        if (ZoomVignette != null)
            ZoomVignette.SetActive(zoom);

        if (CurrentWeapon != null && CurrentWeapon.MuzzleFlash != null)
            CurrentWeapon.MuzzleFlash.gameObject.SetActive(!zoom);
        PlayerFollowCamera.m_Lens.FieldOfView = zoom ? CurrentWeaponSO.ZoomAmount : DefaultFOV;
        WeaponCamera.fieldOfView = zoom ? CurrentWeaponSO.ZoomAmount : DefaultWeaponFOV;
        firstPersonController.ChangeRotationSpeed(zoom ? CurrentWeaponSO.ZoomRotationSpeed : DefaultRotationSpeed);
    }

    public void DisableWeapon()
    {
        SetZoom(false);

        wasFiringAutomatically = false;

        if (starterAssetsInputs != null)
        {
            starterAssetsInputs.ShootInput(false);
            starterAssetsInputs.ZoomInput(false);
        }

        enabled = false;
    }
}
