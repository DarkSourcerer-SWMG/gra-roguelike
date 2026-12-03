using UnityEngine;

public class AmmoPickup : MonoBehaviour
{
    [Tooltip("Leave empty to refill the gun the player is holding (or, if that's full, another gun they own).")]
    [SerializeField] WeaponSO weaponSO;
    [Tooltip("Ammo given when Weapon SO is set.")]
    [SerializeField] int ammount = 12;
    [Tooltip("When Weapon SO is empty: how many magazines' worth of ammo the pickup gives.")]
    [SerializeField] float magazines = 1.5f;
    [SerializeField] AudioClip[] pickupSounds;

    const string PLAYER_STRING = "Player";

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag(PLAYER_STRING)) return;

        ActiveWeapon activeWeapon = other.GetComponentInChildren<ActiveWeapon>();
        if (activeWeapon && Give(activeWeapon))
        {
            SoundFX.Play(pickupSounds, 0.7f);
            Destroy(gameObject);
        }
    }

    // Stays on the floor (returns false) if every gun it could fill is already full
    bool Give(ActiveWeapon activeWeapon)
    {
        if (weaponSO) return activeWeapon.AddAmmo(weaponSO, ammount);

        if (TryGive(activeWeapon, activeWeapon.CurrentWeapon)) return true;
        foreach (WeaponSO weapon in activeWeapon.Weapons)
            if (TryGive(activeWeapon, weapon)) return true;
        return false;
    }

    bool TryGive(ActiveWeapon activeWeapon, WeaponSO weapon)
    {
        if (!weapon || !weapon.UsesAmmo) return false;
        int amount = Mathf.Max(1, Mathf.CeilToInt(weapon.MagazineSize * magazines));
        return activeWeapon.AddAmmo(weapon, amount);
    }
}
