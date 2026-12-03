using StarterAssets;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Esc / gamepad Start pauses the game in any level (any scene with a FirstPersonController).
// Created automatically when the game starts and kept across scenes together with SaveTracker,
// so no scene needs to be edited. Also applies the mouse sensitivity setting to the player.
public class PauseMenu : MonoBehaviour
{
    const string HubScene = "Hub";
    const string MainMenuScene = "MainMenu";

    public static bool IsPaused { get; private set; }
    public static bool InLevel => instance && instance.player;
    // Set while a level is ending (fade to the hub) so the game can't be paused mid-transition
    public static bool Blocked { get; set; }

    static PauseMenu instance;

    FirstPersonController player;
    StarterAssetsInputs inputs;
    PlayerInput playerInput;
    float baseLookSpeed = 1f;

    Canvas canvas;
    Text stats;
    Button resumeButton, settingsButton;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void CreateGameSystems()
    {
        var go = new GameObject("Game Systems");
        DontDestroyOnLoad(go);
        go.AddComponent<PauseMenu>();
        go.AddComponent<SaveTracker>();
    }

    private void Awake()
    {
        instance = this;
        BuildUI();
        canvas.gameObject.SetActive(false);
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        GameSettings.Changed += ApplySensitivity;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        GameSettings.Changed -= ApplySensitivity;
    }

    private void Start() => GameSettings.Apply();

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Single) return;
        ResetPauseState();
        Blocked = false;

        player = FindFirstObjectByType<FirstPersonController>();
        inputs = player ? player.GetComponentInChildren<StarterAssetsInputs>() : null;
        playerInput = player ? player.GetComponentInChildren<PlayerInput>() : null;
        baseLookSpeed = player ? player.RotationSpeed : 1f;
        ApplySensitivity();
    }

    void ApplySensitivity()
    {
        if (player) player.RotationSpeed = baseLookSpeed * GameSettings.Sensitivity;
    }

    private void Update()
    {
        bool pressed = (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                    || (Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame);
        if (!pressed) return;

        // Esc backs out of the settings screen first (in the main menu too)
        if (SettingsPanel.IsOpen)
        {
            SettingsPanel.Close();
            return;
        }
        if (!player || Blocked) return;

        if (IsPaused) Resume();
        else Pause();
    }

    public void Pause()
    {
        IsPaused = true;
        Time.timeScale = 0f;
        AudioListener.pause = true;

        // Mouse look isn't scaled by time, so input has to be switched off as well
        if (playerInput) playerInput.DeactivateInput();
        if (inputs)
        {
            inputs.move = inputs.look = Vector2.zero;
            inputs.shoot = inputs.jump = inputs.sprint = inputs.reload = false;
            inputs.switchWeapon = 0f;
            inputs.cursorLocked = false;
        }
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        MenuUI.EnsureEventSystem();
        SaveData save = SaveSystem.Data;
        stats.text = $"SECTORS CLEARED {save.clearedWorlds.Count}  //  KILLS {save.kills}  //  TIME {SaveSystem.FormatPlayTime(save.playTime)}";
        canvas.gameObject.SetActive(true);
        MenuUI.Select(resumeButton);
    }

    public void Resume()
    {
        ResetPauseState();
        if (playerInput) playerInput.ActivateInput();
        if (inputs) inputs.cursorLocked = true;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void ResetPauseState()
    {
        IsPaused = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;
        if (SettingsPanel.IsOpen) SettingsPanel.Close();
        if (canvas) canvas.gameObject.SetActive(false);
    }

    void LeaveLevel(string scene)
    {
        ResetPauseState();
        SaveSystem.Save();
        SceneManager.LoadScene(scene);
    }

    void QuitGame()
    {
        SaveSystem.Save();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    void BuildUI()
    {
        canvas = MenuUI.CreateCanvas("Pause Menu", 90, 0.7f);
        canvas.transform.SetParent(transform, false);
        Transform root = canvas.transform;

        MenuUI.Label(root, "PAUSED", 80, new Vector2(0f, 1f), new Vector2(110f, -170f), new Vector2(1100f, 120f));
        MenuUI.Label(root, "// SYSTEMS HALTED", 28, new Vector2(0f, 1f), new Vector2(116f, -260f), new Vector2(900f, 40f), alpha: 0.6f);
        stats = MenuUI.Label(root, "", 24, new Vector2(0f, 1f), new Vector2(116f, -310f), new Vector2(1400f, 36f), alpha: 0.6f);

        // Bottom-up like the main menu
        MenuUI.Button(root, "QUIT GAME", new Vector2(110f, 120f), QuitGame);
        MenuUI.Button(root, "MAIN MENU", new Vector2(110f, 210f), () => LeaveLevel(MainMenuScene));
        MenuUI.Button(root, "RETURN TO SHIP", new Vector2(110f, 300f), () => LeaveLevel(HubScene));
        settingsButton = MenuUI.Button(root, "SETTINGS", new Vector2(110f, 390f), () => SettingsPanel.Open(() => MenuUI.Select(settingsButton)));
        resumeButton = MenuUI.Button(root, "RESUME", new Vector2(110f, 480f), Resume);
    }
}
