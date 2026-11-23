using TMPro;
using UnityEngine;


public class AmmoUI : MonoBehaviour
{
    [SerializeField] ActiveWeapon activeWeapon;
    [SerializeField] GameObject display;
    [SerializeField] TMP_Text ammoText;

    private void OnEnable() { activeWeapon.AmmoChanged += Refresh; }
    private void OnDisable() { activeWeapon.AmmoChanged -= Refresh; }

    void Refresh(int current, int max)
    {
        bool show = current >= 0;
        display.SetActive(show);
        if (show) ammoText.text = $"{current} / {max}";
    }
}
