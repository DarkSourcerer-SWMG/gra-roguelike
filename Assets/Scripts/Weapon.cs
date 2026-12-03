using UnityEngine;

public class Weapon : MonoBehaviour
{
    [SerializeField] ParticleSystem muzzleFlash;
    Animator animator;
    WeaponSO meleeWeaponSO;
    const string ATTACK_STRING = "Attack";
    const string FIRE_STRING = "Fire";
    const string RELOAD_STRING = "Reload";

    private void Awake()
    {
        animator = GetComponentInChildren<Animator>();
    }


    public void Shoot(WeaponSO weaponSO)
    {
        SoundFX.Play(weaponSO.ShootSounds, weaponSO.ShootVolume);

        if (weaponSO.IsMelee)
        {
            // The hit is resolved by an Animation Event when the blade reaches the crosshair.
            meleeWeaponSO = weaponSO;
            animator.Play(ATTACK_STRING, 0, 0f);
            return;
        }

        if(muzzleFlash)muzzleFlash.Play();
        if (animator) animator.Play(FIRE_STRING, 0, 0f);
        ProcessHit(weaponSO);
    }

    public void PlayReload()
    {
        if(animator) animator.Play(RELOAD_STRING, 0, 0f);
    }

    public void ResolveMeleeHit()
    {
        ProcessHit(meleeWeaponSO);
    }

    void ProcessHit(WeaponSO weaponSO)
    {
        float range = weaponSO.IsMelee ? weaponSO.MeleeRange : Mathf.Infinity;
        RaycastHit hit;

        if (Physics.Raycast(Camera.main.transform.position, Camera.main.transform.forward, out hit, range,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            EnemyHealth enemyHealth = hit.collider.GetComponent<EnemyHealth>();
            enemyHealth?.TakeDamage(weaponSO.Damage);
            Instantiate(weaponSO.HitVFXPrefab,hit.point,Quaternion.LookRotation(hit.normal));
        }
        
    }
}
