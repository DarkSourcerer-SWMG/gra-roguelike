using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Main menu. With a save file:  CONTINUE / NEW GAME / SETTINGS / QUIT
//            Without one:       PLAY / SETTINGS / QUIT
// The scene only has PLAY and QUIT buttons; the others are copies of PLAY made at runtime so they
// look the same. PLAY doubles as CONTINUE.
public class MainMenu : MonoBehaviour
{
    [SerializeField] Button playButton;
    [SerializeField] Button quitButton;
    [SerializeField] Image fade;
    [SerializeField] string hubScene = "Hub";

    const float ButtonSpacing = 90f;

    Button newGameButton;
    Button settingsButton;
    bool leaving;
    bool confirmingNewGame;
    Coroutine confirmTimeout;

    void Start()
    {
        MenuShared.FreeCursor();
        BuildButtons();
        MenuShared.ApplyMonospaceFont(this);
        playButton.onClick.AddListener(Play);
        quitButton.onClick.AddListener(Quit);
        playButton.Select();
        StartCoroutine(MenuShared.Fade(fade, 1f, 0f, 1.2f));
    }

    void BuildButtons()
    {
        bool hasSave = SaveSystem.HasSave;
        Vector2 bottom = ((RectTransform)quitButton.transform).anchoredPosition;   // QUIT stays where it is

        settingsButton = Copy(playButton, "SETTINGS", OpenSettings);
        Place(settingsButton, bottom + Vector2.up * ButtonSpacing);

        int row = 2;
        if (hasSave)
        {
            newGameButton = Copy(playButton, "NEW GAME", NewGame);
            Place(newGameButton, bottom + Vector2.up * ButtonSpacing * row++);
        }
        Place(playButton, bottom + Vector2.up * ButtonSpacing * row);
        SetCaption(playButton, hasSave ? "CONTINUE" : "PLAY");

        if (hasSave)
        {
            SaveData save = SaveSystem.Data;
            Vector2 at = ((RectTransform)playButton.transform).anchoredPosition + new Vector2(MenuUI.ButtonSize.x + 24f, 0f);
            Text info = MenuUI.Label(playButton.transform.parent,
                $"LAST SAVE {save.lastSaved}  //  SECTORS {save.clearedWorlds.Count}  //  KILLS {save.kills}  //  {SaveSystem.FormatPlayTime(save.playTime)}",
                22, Vector2.zero, at, new Vector2(1100f, MenuUI.ButtonSize.y), TextAnchor.MiddleLeft, 0.6f);
            info.name = "Save Info";
        }
    }

    static Button Copy(Button original, string caption, UnityEngine.Events.UnityAction onClick)
    {
        Button copy = Instantiate(original, original.transform.parent);
        copy.name = caption + " Button";
        copy.onClick.RemoveAllListeners();
        copy.onClick.AddListener(onClick);
        SetCaption(copy, caption);
        return copy;
    }

    static void Place(Button button, Vector2 position) => ((RectTransform)button.transform).anchoredPosition = position;

    static void SetCaption(Button button, string caption)
    {
        Text label = button.GetComponentInChildren<Text>();
        if (label) label.text = "> " + caption;
    }

    void Play()
    {
        if (!SaveSystem.HasSave) SaveSystem.NewGame();
        GoToHub();
    }

    // Asks for a second click before wiping the save
    void NewGame()
    {
        if (!confirmingNewGame)
        {
            confirmingNewGame = true;
            SetCaption(newGameButton, "ERASE SAVE? CLICK AGAIN");
            confirmTimeout = StartCoroutine(CancelConfirm());
            return;
        }
        if (confirmTimeout != null) StopCoroutine(confirmTimeout);
        SaveSystem.NewGame();
        GoToHub();
    }

    IEnumerator CancelConfirm()
    {
        yield return new WaitForSeconds(3f);
        confirmingNewGame = false;
        SetCaption(newGameButton, "NEW GAME");
    }

    void OpenSettings()
    {
        SettingsPanel.Open(() => settingsButton.Select());
    }

    void GoToHub()
    {
        if (leaving) return;
        leaving = true;
        StartCoroutine(MenuShared.FadeAndLoad(fade, hubScene));
    }

    void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
