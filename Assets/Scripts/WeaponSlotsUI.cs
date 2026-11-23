using UnityEngine;
using System.Collections.Generic;
using UnityEngine.UI;

public class WeaponSlotsUI : MonoBehaviour
{
    [SerializeField] ActiveWeapon activeWeapon;
    [Tooltip("Background Image for a slot, with a child Image for the iconl.")]
    [SerializeField] Image slotPrefab;
    [SerializeField] Color activeColor = new Color(1f, 0.8f, 0.2f, 1f);
    [SerializeField] Color inactiveColor = new Color(0f, 0f, 0f, 0.5f);
    [SerializeField] float activeScale = 1.15f;

    readonly List<Image> slots = new List<Image>();

    void OnEnable() { activeWeapon.WeaponsChanged += Refresh; }
    private void OnDisable() { activeWeapon.WeaponsChanged -= Refresh; }

    void Refresh(IReadOnlyList<WeaponSO> weapons, int activeIndex)
    {
        while (slots.Count < weapons.Count)
            slots.Add(Instantiate(slotPrefab, transform));

        for(int i = 0; i < slots.Count; i++)
        {
            bool used = i < weapons.Count;
            slots[i].gameObject.SetActive(used);
            if (!used) continue;

            Image icon = slots[i].transform.GetChild(0).GetComponent<Image>();
            icon.sprite = weapons[i].Icon;
            icon.enabled = weapons[i].Icon != null;

            bool isActive = i == activeIndex;
            slots[i].color = isActive ? activeColor : inactiveColor;
            slots[i].transform.localScale = Vector3.one * (isActive ? activeScale : 1f);
        }
    }
}
