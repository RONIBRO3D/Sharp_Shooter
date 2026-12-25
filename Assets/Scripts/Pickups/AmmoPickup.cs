using UnityEngine;
using UnityEngine.Rendering;

public class AmmoPickup : BasePickup
{
    [SerializeField] int AmmoAmount = 100;
    protected override bool TryPickUp(ActiveWepon activeWepon)
    {
        return activeWepon.TryAddAmmo(AmmoAmount);
    }
}
