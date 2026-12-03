using UnityEngine;

[CreateAssetMenu(fileName = "WeaponSO", menuName = "Scriptable Objects/WeaponSO")]
public class WeaponSO : ScriptableObject
{
    public bool IsMelee = false;
    public float MeleeRange = 2.5f;
    public GameObject WeaponPrefab;
    public int Damage = 1;
    public float FireRate = .5f;
    public GameObject HitVFXPrefab;
    public bool IsAutomatic = false;
    public Sprite Icon;
    public bool UsesAmmo = false;
    public int MaxAmmo = 36;
    public int StartingAmmo = 12;
    public int MagazineSize = 8;
    public float ReloadTime = 1.5f;

    [Header("Sounds")]
    public AudioClip[] ShootSounds;
    [Range(0f, 1f)] public float ShootVolume = 0.8f;
    public AudioClip ReloadStartSound;
    public AudioClip ReloadEndSound;

}
