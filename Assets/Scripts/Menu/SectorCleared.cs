using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// End of a level: after the boss's death animation, shows "SECTOR CLEARED", fades out and
// returns to the hub. Called by Boss.Die() (which also marks the world cleared in the save).
public class SectorCleared : MonoBehaviour
{
    const string HubScene = "Hub";

    public static void Begin(float delay = 4f)
    {
        var cleared = new GameObject("Sector Cleared").AddComponent<SectorCleared>();
        cleared.StartCoroutine(cleared.Run(delay));
    }

    IEnumerator Run(float delay)
    {
        yield return new WaitForSeconds(delay);   // scaled: pausing holds it

        Canvas canvas = MenuUI.CreateCanvas("Sector Cleared UI", 80, 0f);
        canvas.transform.SetParent(transform, false);
        CanvasGroup group = canvas.GetComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = false;

        Vector2 centre = new Vector2(0.5f, 0.5f);
        MenuUI.Label(canvas.transform, "SECTOR CLEARED", 96, centre, new Vector2(0f, 40f), new Vector2(1600f, 140f), TextAnchor.MiddleCenter);
        SaveData save = SaveSystem.Data;
        MenuUI.Label(canvas.transform, $"// RETURNING TO SHIP    KILLS {save.kills}    SECTORS {save.clearedWorlds.Count}",
            28, centre, new Vector2(0f, -50f), new Vector2(1600f, 40f), TextAnchor.MiddleCenter, 0.7f);

        RectTransform fadeRect = MenuUI.Rect("Fade", canvas.transform, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
        fadeRect.anchorMax = Vector2.one;
        Image fade = fadeRect.gameObject.AddComponent<Image>();
        fade.color = new Color(0f, 0f, 0f, 0f);
        fade.raycastTarget = false;

        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.8f)
        {
            group.alpha = t;
            yield return null;
        }
        group.alpha = 1f;
        yield return new WaitForSeconds(3f);

        PauseMenu.Blocked = true;
        yield return MenuShared.Fade(fade, 0f, 1f, 1.2f);
        SaveSystem.Save();
        SceneManager.LoadScene(HubScene);
    }
}
