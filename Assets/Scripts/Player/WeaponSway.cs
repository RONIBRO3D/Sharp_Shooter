using UnityEngine;

[DefaultExecutionOrder(100)]
public class WeaponSway : MonoBehaviour
{
    [Header("Weapon Sway Settings")]
    [SerializeField, Min(0f)] private float swayAmount = 0.015f;
    [SerializeField, Min(0f)] private float maxSwayAngle = 2f;
    [SerializeField, Min(0.1f)] private float smoothSpeed = 14f;

    private Transform cameraRoot;
    private Vector3 previousAngles;
    private Vector2 currentSway;

    private void Awake()
    {
        cameraRoot = transform.parent;
    }

    private void OnEnable()
    {
        previousAngles = cameraRoot.eulerAngles;
    }

    private void LateUpdate()
    {
        Vector3 currentAngles = cameraRoot.eulerAngles;

        Vector2 rotationDelta = new Vector2(Mathf.DeltaAngle(previousAngles.x, currentAngles.x),
            Mathf.DeltaAngle(previousAngles.y, currentAngles.y));

        previousAngles = currentAngles;

        if (Time.deltaTime <= 0f) return;

        Vector2 targetSway = -rotationDelta * (swayAmount / Time.deltaTime);

        targetSway = Vector2.ClampMagnitude(targetSway, maxSwayAngle);

        float smoothing = 1f - Mathf.Exp(-smoothSpeed * Time.deltaTime);

        currentSway = Vector2.Lerp(currentSway, targetSway, smoothing);

        transform.localRotation = Quaternion.Euler(currentSway.x, currentSway.y, 0f);

    }

    private void OnDisable()
    {
        currentSway = Vector2.zero;
        transform.localRotation = Quaternion.identity;
    }
}