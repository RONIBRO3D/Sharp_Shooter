using System;
using UnityEngine;

public abstract class BasePickup : MonoBehaviour
{
    [SerializeField] float RotationSpeed = 100f;

    private bool pickupLocked;

    private void Update()
    {
        transform.Rotate(0f, RotationSpeed * Time.deltaTime, 0f);
    }

    public void OnTriggerEnter(Collider other)
    {
        if (pickupLocked || !isActiveAndEnabled) return;

        if (!other.CompareTag("Player")) return;

        ActiveWepon activeWepon = other.GetComponentInChildren<ActiveWepon>();

        if (activeWepon == null || !activeWepon.isActiveAndEnabled) return;

        pickupLocked = true;

        if (!TryPickUp(activeWepon))
        {
            pickupLocked = false;
            return;
        }

        Destroy(gameObject);
    }
    protected abstract bool TryPickUp(ActiveWepon activeWepon);
}
