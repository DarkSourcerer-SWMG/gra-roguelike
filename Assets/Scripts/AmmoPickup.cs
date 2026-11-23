using UnityEngine;

public class AmmoPickup : MonoBehaviour
{
    [SerializeField] WeaponSO weaponSO;
    [SerializeField] int ammount = 12;

    const string PLAYER_STRING = "Player";

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag(PLAYER_STRING)) return;

        ActiveWeapon activeWeapon = other.GetComponentInChildren<ActiveWeapon>();
        if (activeWeapon && activeWeapon.AddAmmo(weaponSO, ammount))
            Destroy(gameObject);
    }
    
}
