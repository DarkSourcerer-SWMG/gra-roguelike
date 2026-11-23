using System.Collections.Generic;
using System.Collections;
using StarterAssets;
using UnityEngine;

public class ActiveWeapon : MonoBehaviour
{
    [Tooltip("Weapon the player starts with. If a weapon is already a child of this object, it should match this.")]
    [SerializeField] WeaponSO weaponSO;
    [Tooltip("Weapons the player can scroll through. Pickups add to this list.")]
    [SerializeField] List<WeaponSO> weapons = new List<WeaponSO>();

    public event System.Action<IReadOnlyList<WeaponSO>, int> WeaponsChanged;
    public event System.Action<int, int> AmmoChanged;
    readonly Dictionary<WeaponSO, int> ammo = new Dictionary<WeaponSO, int>();
    readonly Dictionary<WeaponSO, int> magazine = new Dictionary<WeaponSO, int>();
    Coroutine reloadRoutine;
    Animator animator;
    StarterAssetsInputs starterAssetsInputs;
    Weapon currentWeapon;
    int currentWeaponIndex = 0;
    float timeSinceLastShot = 0f;

    const string SHOOT_STRING = "Shoot";
    

    private void Awake()
    {
        starterAssetsInputs = GetComponentInParent<StarterAssetsInputs>();
        animator = GetComponent<Animator>();
    }

    private void Start()
    {
        if (!weapons.Contains(weaponSO)) weapons.Insert(0, weaponSO);
        currentWeaponIndex = weapons.IndexOf(weaponSO);

        currentWeapon = GetComponentInChildren<Weapon>();
        if (!currentWeapon) SwitchWeapon(weaponSO);
        WeaponsChanged?.Invoke(weapons, currentWeaponIndex);
        RaiseAmmoChanged();
    }

    void Update()
    {
        timeSinceLastShot += Time.deltaTime;
        HandleSwitchWeapon();
        HandleReload();
        HandleShoot();
    }

    // Called by WeaponPickup: adds the weapon to the list (if new) and equips it.
    public void SwitchWeapon(WeaponSO weaponSO)
    {
        if(reloadRoutine != null)
        {
            StopCoroutine(reloadRoutine);
            reloadRoutine = null;
        }

        if (!weapons.Contains(weaponSO)) weapons.Add(weaponSO);
        currentWeaponIndex = weapons.IndexOf(weaponSO);

        if (currentWeapon)
        {
            Destroy(currentWeapon.gameObject);
        }

        Weapon newWeapon = Instantiate(weaponSO.WeaponPrefab, transform).GetComponent<Weapon>();
        currentWeapon = newWeapon;
        this.weaponSO = weaponSO;
        timeSinceLastShot = 0f;
        starterAssetsInputs.ShootInput(false);
        WeaponsChanged?.Invoke(weapons, currentWeaponIndex);
        RaiseAmmoChanged();
    }

    void HandleSwitchWeapon()
    {
        float scroll = starterAssetsInputs.switchWeapon;
        if (scroll == 0f) return;
        starterAssetsInputs.SwitchWeaponInput(0f);

        if (weapons.Count < 2) return;

        int direction = scroll > 0f ? 1 : -1;
        int newIndex = (currentWeaponIndex + direction + weapons.Count) % weapons.Count;
        SwitchWeapon(weapons[newIndex]);
    }

    void HandleShoot()
    {

        if (!starterAssetsInputs.shoot) return;
        if (reloadRoutine != null) return;

        if(timeSinceLastShot >= weaponSO.FireRate)
        {
            if(weaponSO.UsesAmmo && GetMagazine(weaponSO) <= 0)
            {
                TryReload();
                starterAssetsInputs.ShootInput(false);
                return;
            }

            currentWeapon.Shoot(weaponSO);
            if (!weaponSO.IsMelee)
            {
                animator.Play(SHOOT_STRING, 0, 0f);
            }
            timeSinceLastShot = 0f;

            if (weaponSO.UsesAmmo)
            {
                magazine[weaponSO]--;
                RaiseAmmoChanged();
            }
        }

        if (!weaponSO.IsAutomatic)
        {
        starterAssetsInputs.ShootInput(false);
        }

    }

    int GetAmmo(WeaponSO weapon)
    {
        if (!ammo.ContainsKey(weapon)) ammo[weapon] = weapon.StartingAmmo;
        return ammo[weapon];
    }

    int GetMagazine(WeaponSO weapon)
    {
        if (!magazine.ContainsKey(weapon)) magazine[weapon] = weapon.MagazineSize;
        return magazine[weapon];
    }

    void HandleReload()
    {
        if (!starterAssetsInputs.reload) return;
        starterAssetsInputs.ReloadInput(false);
        TryReload();
    }

    void TryReload()
    {
        if (!weaponSO.UsesAmmo || reloadRoutine != null) return;
        if (GetMagazine(weaponSO) >= weaponSO.MagazineSize) return;
        if (GetAmmo(weaponSO) <= 0) return;

        reloadRoutine = StartCoroutine(ReloadRoutine(weaponSO));
    }

    

    IEnumerator ReloadRoutine(WeaponSO weapon)
    {
        currentWeapon.PlayReload();
        yield return new WaitForSeconds(weapon.ReloadTime);

        int needed = weapon.MagazineSize - GetMagazine(weapon);
        int taken = Mathf.Min(needed, GetAmmo(weapon));
        magazine[weapon] += taken;
        ammo[weapon] -= taken;

        reloadRoutine = null;
        RaiseAmmoChanged();
    }

    public bool AddAmmo(WeaponSO weapon, int amount)
    {
        int current = GetAmmo(weapon);
        if (current >= weapon.MaxAmmo) return false;

        ammo[weapon] = Mathf.Min(current + amount, weapon.MaxAmmo);
        if (weapon == weaponSO) RaiseAmmoChanged();
        return true;
    }

    void RaiseAmmoChanged()
    {
        if (!weaponSO.UsesAmmo) { AmmoChanged?.Invoke(-1, 0);return; }
        AmmoChanged?.Invoke(GetMagazine(weaponSO), GetAmmo(weaponSO));
    }
}
