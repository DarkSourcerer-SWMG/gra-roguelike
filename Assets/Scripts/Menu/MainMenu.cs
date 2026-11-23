using UnityEngine;
using UnityEngine.UI;

public class MainMenu : MonoBehaviour
{
    [SerializeField] Button playButton;
    [SerializeField] Button quitButton;
    [SerializeField] Image fade;
    [SerializeField] string hubScene = "Hub";

    bool leaving;

    void Start()
    {
        MenuShared.FreeCursor();
        MenuShared.ApplyMonospaceFont(this);
        playButton.onClick.AddListener(Play);
        quitButton.onClick.AddListener(Quit);
        playButton.Select();
        StartCoroutine(MenuShared.Fade(fade, 1f, 0f, 1.2f));
    }

    void Play()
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
