using UnityEngine;

// Player options, stored in PlayerPrefs so they survive a "New Game".
public static class GameSettings
{
    const string VolumeKey = "settings.volume";
    const string SensitivityKey = "settings.sensitivity";

    public const float MinSensitivity = 0.2f;
    public const float MaxSensitivity = 3f;

    // Raised whenever a setting changes (PauseMenu re-applies mouse sensitivity to the player)
    public static event System.Action Changed;

    public static float Volume
    {
        get => PlayerPrefs.GetFloat(VolumeKey, 0.8f);
        set { PlayerPrefs.SetFloat(VolumeKey, Mathf.Clamp01(value)); Apply(); }
    }

    // Multiplier on the player's look speed
    public static float Sensitivity
    {
        get => PlayerPrefs.GetFloat(SensitivityKey, 1f);
        set { PlayerPrefs.SetFloat(SensitivityKey, Mathf.Clamp(value, MinSensitivity, MaxSensitivity)); Apply(); }
    }

    // Unity remembers the window mode itself
    public static bool Fullscreen
    {
        get => Screen.fullScreen;
        set => Screen.fullScreen = value;
    }

    public static void Apply()
    {
        AudioListener.volume = Volume;
        Changed?.Invoke();
    }

    public static void Save() => PlayerPrefs.Save();
}
