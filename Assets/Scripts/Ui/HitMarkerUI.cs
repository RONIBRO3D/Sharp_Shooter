using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public class HitMarkerUI : MonoBehaviour
{
    [SerializeField, Min(0.01f)]
    private float fadeDuration = 0.15f;

    private Image hitMarker;

    private void Awake()
    {
        hitMarker = GetComponent<Image>();
    }

    private void OnEnable()
    {
        hitMarker.canvasRenderer.SetAlpha(0f);
        Weapon.HitConfirmed += ShowHitMarker;
    }

    private void OnDisable()
    {
        Weapon.HitConfirmed -= ShowHitMarker;
    }

    private void ShowHitMarker()
    {
        hitMarker.canvasRenderer.SetAlpha(1f);
        hitMarker.CrossFadeAlpha(0f, fadeDuration, true);
    }
}