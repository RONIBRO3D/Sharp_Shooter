using UnityEngine;

[CreateAssetMenu(fileName = "WeaponSO", menuName = "Scriptable Objects/WeaponSO")]
public class WeaponSO : ScriptableObject
{
    public GameObject WeaponPrefab;
    public int Damage = 1;
    public float FireRate = 1f;
    public GameObject HitVFXprefab;
    public bool IsAutomatic = false;
    public bool CanZoom = false;
    public float ZoomAmount = 10f;
    public float ZoomRotationSpeed;
    public int MagazineSize = 30;

    [Header("Audio Settings")]
    public AudioClip FireSound;
    [Range(0f, 1f)]
    public float FireVolume = 1f;
}
