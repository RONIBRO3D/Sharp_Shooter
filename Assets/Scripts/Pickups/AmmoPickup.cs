using UnityEngine;
using UnityEngine.Rendering;

public class AmmoPickup : BasePickup
{
    [SerializeField] int AmmoAmount = 100;
    protected override void OnPickUp(ActiveWepon activeWepon)
    {
       activeWepon.AdjustAmmo(AmmoAmount);
    }

}
