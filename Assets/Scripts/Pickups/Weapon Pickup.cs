using UnityEngine;

public class WeaponPickup : BasePickup
{
    [SerializeField] WeaponSO weaponSO;
    protected override bool TryPickUp(ActiveWepon activeWepon)
    {
        return activeWepon.TryPickUpWeapon(weaponSO);
    }
}
