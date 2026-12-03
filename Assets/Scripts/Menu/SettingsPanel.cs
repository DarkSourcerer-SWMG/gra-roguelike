using UnityEngine;
using UnityEngine.UI;

// Settings screen (volume, mouse sensitivity, fullscreen), opened from the main menu and the pause
// menu. Built in code on its own canvas on top of whatever opened it; Esc or BACK closes it.
public static class SettingsPanel
{
    static GameObject canvasObject;
    static System.Action onClosed;

    public static bool IsOpen => canvasObject;

    public static void Open(System.Action closed = null)
    {
        if (IsOpen) return;
        onClosed = closed;
        MenuUI.EnsureEventSystem();

        Canvas canvas = MenuUI.CreateCanvas("Settings", 120, 0.8f);
        canvasObject = canvas.gameObject;
        Transform root = canvas.transform;

        MenuUI.Label(root, "SETTINGS", 80, new Vector2(0f, 1f), new Vector2(110f, -170f), new Vector2(1100f, 120f));
        MenuUI.Label(root, "// CONFIGURATION", 28, new Vector2(0f, 1f), new Vector2(116f, -260f), new Vector2(900f, 40f), alpha: 0.6f);

        // Laid out bottom-up like the main menu buttons
        Button back = MenuUI.Button(root, "BACK", new Vector2(110f, 120f), Close);

        Button fullscreen = null;
        fullscreen = MenuUI.Button(root, FullscreenCaption(), new Vector2(110f, 210f), () =>
        {
            GameSettings.Fullscreen = !GameSettings.Fullscreen;
            // Screen.fullScreen only changes at the end of the frame, so show the value we asked for
            MenuUI.SetCaption(fullscreen, $"FULLSCREEN: {(GameSettings.Fullscreen ? "OFF" : "ON")}");
        });

        Text sensLabel = MenuUI.Label(root, "", 26, Vector2.zero, new Vector2(110f, 360f), new Vector2(600f, 36f));
        sensLabel.rectTransform.pivot = Vector2.zero;
        Slider sensitivity = MenuUI.Slider(root, new Vector2(110f, 330f), GameSettings.MinSensitivity, GameSettings.MaxSensitivity,
            GameSettings.Sensitivity, v => { GameSettings.Sensitivity = v; sensLabel.text = $"MOUSE SENSITIVITY  {v:0.00}x"; });
        sensLabel.text = $"MOUSE SENSITIVITY  {GameSettings.Sensitivity:0.00}x";

        Text volumeLabel = MenuUI.Label(root, "", 26, Vector2.zero, new Vector2(110f, 450f), new Vector2(600f, 36f));
        volumeLabel.rectTransform.pivot = Vector2.zero;
        Slider volume = MenuUI.Slider(root, new Vector2(110f, 420f), 0f, 1f, GameSettings.Volume,
            v => { GameSettings.Volume = v; volumeLabel.text = $"MASTER VOLUME  {Mathf.RoundToInt(v * 100f)}%"; });
        volumeLabel.text = $"MASTER VOLUME  {Mathf.RoundToInt(GameSettings.Volume * 100f)}%";

        MenuUI.Select(volume);
    }

    static string FullscreenCaption() => $"FULLSCREEN: {(GameSettings.Fullscreen ? "ON" : "OFF")}";

    public static void Close()
    {
        if (!IsOpen) return;
        GameSettings.Save();
        Object.Destroy(canvasObject);
        canvasObject = null;
        System.Action closed = onClosed;
        onClosed = null;
        closed?.Invoke();
    }
}
