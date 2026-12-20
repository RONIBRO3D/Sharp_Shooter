using System;
using UnityEngine;

public abstract class BasePickup : MonoBehaviour
{
    [SerializeField] float RotationSpeed = 100f;

    private void Update()
    {
        transform.Rotate(0f, RotationSpeed * Time.deltaTime, 0f);
    }

    public void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        ActiveWepon activeWepon = other.GetComponentInChildren<ActiveWepon>();

        if (activeWepon == null || !activeWepon.isActiveAndEnabled)
        {
            return;
        }
        OnPickUp(activeWepon);
        Destroy(gameObject);
    }

    protected abstract void OnPickUp(ActiveWepon activeWepon);

}
