using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Small helpers shared by the main menu and the hub: free cursor, HUD-style monospace font,
// fade to black and scene loading.
public static class MenuShared
{
    public static void FreeCursor()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    // Same OS monospace font the in-game HUD uses
    public static void ApplyMonospaceFont(Component root)
    {
        Font font = Font.CreateDynamicFontFromOSFont(new[] { "Consolas", "Lucida Console", "Courier New" }, 32);
        if (!font) return;
        foreach (Text text in root.GetComponentsInChildren<Text>(true)) text.font = font;
    }

    public static IEnumerator Fade(Image fade, float from, float to, float duration)
    {
        if (!fade) yield break;
        fade.gameObject.SetActive(true);
        Color c = fade.color;
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / duration)
        {
            c.a = Mathf.Lerp(from, to, t);
            fade.color = c;
            yield return null;
        }
        c.a = to;
        fade.color = c;
        fade.raycastTarget = to > 0.01f;
    }

    public static IEnumerator FadeAndLoad(Image fade, string scene, float duration = 0.8f)
    {
        yield return Fade(fade, 0f, 1f, duration);
        SceneManager.LoadScene(scene);
    }
}
