using UnityEngine;

public class WeaponPickup : BasePickup
{
    [SerializeField] WeaponSO weaponSO;
    protected override bool TryPickUp(ActiveWeapon activeWepon)
    {
        return activeWepon.TryPickUpWeapon(weaponSO);
    }
}
