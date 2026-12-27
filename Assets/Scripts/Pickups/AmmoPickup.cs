using UnityEngine;

public class AmmoPickup : BasePickup
{
    [SerializeField] int AmmoAmount = 100;
    protected override bool TryPickUp(ActiveWeapon activeWepon)
    {
        return activeWepon.TryAddAmmo(AmmoAmount);
    }
}
