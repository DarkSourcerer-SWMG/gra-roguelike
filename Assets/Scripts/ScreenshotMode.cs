using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class ScreenshotMode : MonoBehaviour
{
    [SerializeField] Key toggleKey = Key.F1;
    [SerializeField] Key screenshotKey = Key.F12;
    [Tooltip("Also hide UI that floats int the world (e.g. enemy health bars),")]
    [SerializeField] bool hideWorldSpaceUI = false;

    bool hidden;
    ActiveWeapon activeWeapon;
    readonly List<Canvas> hiddenCanvases = new List<Canvas>();
    readonly HashSet<Renderer> hiddenRenderers = new HashSet<Renderer>();

    void Start()
    {
        activeWeapon = GetComponentInChildren<ActiveWeapon>();
        if (!activeWeapon) activeWeapon = FindFirstObjectByType<ActiveWeapon>();
    }

    void Update()
    {
        if (Keyboard.current == null) return;

        if (Keyboard.current[toggleKey].wasPressedThisFrame)
            SetHidden(!hidden);

        if (Keyboard.current[screenshotKey].wasPressedThisFrame)
            ScreenCapture.CaptureScreenshot($"Screenshot_{System.DateTime.Now:yyyy-MM-dd_HH-mm-ss}.png", 2);
    }

    void LateUpdate()
    {
        if (!hidden || !activeWeapon) return;

        foreach(Renderer r in activeWeapon.GetComponentsInChildren<Renderer>(true))
        {
            if (!r.enabled) continue;
            r.enabled = false;
            hiddenRenderers.Add(r);
        }
    }

    void SetHidden(bool value)
    {
        hidden = value;

        if (hidden)
        {
            foreach(Canvas c in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (!c.isRootCanvas || !c.enabled) continue;
                if (c.renderMode == RenderMode.WorldSpace && !hideWorldSpaceUI) continue;
                c.enabled = false;
                hiddenCanvases.Add(c);
            }
        }
        else
        {
            foreach (Canvas c in hiddenCanvases) if (c) c.enabled = true;
            hiddenCanvases.Clear();

            foreach (Renderer r in hiddenRenderers) if (r) r.enabled = true;
            hiddenRenderers.Clear();
        }

    }
}
