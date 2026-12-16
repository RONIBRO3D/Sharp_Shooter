using UnityEngine;

public class WeaponPickup : BasePickup
{
    [SerializeField] WeaponSO weaponSO;
    protected override void OnPickUp(ActiveWepon activeWepon)
    {
        activeWepon.SwitchWeapon(weaponSO);
    }
}
