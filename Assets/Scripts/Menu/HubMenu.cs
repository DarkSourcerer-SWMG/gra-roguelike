using UnityEngine;
using UnityEngine.UI;

// Ship hub: pick a world from the list, the planet outside the window changes to match,
// DEPLOY loads that world's scene (locked worlds can't be deployed to yet).
public class HubMenu : MonoBehaviour
{
    [System.Serializable]
    public class World
    {
        public string displayName;
        public string sceneName;
        public string planetId;
        public bool unlocked;
        [TextArea(2, 5)] public string description;
    }

    [SerializeField] World[] worlds;
    [SerializeField] Button[] worldButtons;
    [SerializeField] Text worldName;
    [SerializeField] Text worldStatus;
    [SerializeField] Text worldDescription;
    [SerializeField] Button deployButton;
    [SerializeField] Button backButton;
    [SerializeField] PlanetView planetView;
    [SerializeField] Image fade;
    [SerializeField] string mainMenuScene = "MainMenu";

    [Header("Colours")]
    [SerializeField] Color normalColor = new Color(1f, 0.75f, 0.25f, 0.55f);
    [SerializeField] Color selectedColor = new Color(1f, 0.75f, 0.25f, 1f);
    [SerializeField] Color lockedColor = new Color(0.55f, 0.55f, 0.55f, 0.6f);

    int selected;
    bool leaving;

    void Start()
    {
        MenuShared.FreeCursor();
        MenuShared.ApplyMonospaceFont(this);

        for (int i = 0; i < worldButtons.Length && i < worlds.Length; i++)
        {
            int index = i;
            worldButtons[i].onClick.AddListener(() => Select(index));
            Text label = worldButtons[i].GetComponentInChildren<Text>();
            string tag = !IsUnlocked(i) ? "[LOCKED] " : IsCleared(i) ? "[CLEARED] " : "";
            if (label) label.text = tag + worlds[i].displayName.ToUpperInvariant();
        }
        deployButton.onClick.AddListener(Deploy);
        backButton.onClick.AddListener(Back);

        Select(0);
        worldButtons[0].Select();
        StartCoroutine(MenuShared.Fade(fade, 1f, 0f, 1.2f));
    }

    void Select(int index)
    {
        selected = index;
        World world = worlds[index];
        worldName.text = world.displayName.ToUpperInvariant();
        bool deployable = CanDeploy(index);
        worldStatus.text = !IsUnlocked(index) ? "STATUS: NO LANDING ZONE (LOCKED)"
                         : !deployable ? "STATUS: COORDINATES RECEIVED // LANDING ZONE OFFLINE"
                         : IsCleared(index) ? "STATUS: SECTOR CLEARED // REDEPLOY AVAILABLE"
                         : "STATUS: CLEARED FOR DEPLOYMENT";
        worldStatus.color = deployable ? selectedColor : lockedColor;
        worldDescription.text = world.description;
        deployButton.interactable = deployable;

        for (int i = 0; i < worldButtons.Length && i < worlds.Length; i++)
        {
            Text label = worldButtons[i].GetComponentInChildren<Text>();
            if (!label) continue;
            label.color = !IsUnlocked(i) ? lockedColor : (i == index ? selectedColor : normalColor);
        }
        if (planetView) planetView.Show(world.planetId);
    }

    void Deploy()
    {
        World world = worlds[selected];
        if (leaving || !CanDeploy(selected)) return;
        leaving = true;
        SaveSystem.Data.runs++;
        SaveSystem.Save();
        StartCoroutine(MenuShared.FadeAndLoad(fade, world.sceneName, 1.2f));
    }

    // A world is open if it starts unlocked or the world before it has been cleared (beat its boss)
    bool IsUnlocked(int i) => worlds[i].unlocked || (i > 0 && SaveSystem.IsCleared(worlds[i - 1].sceneName));
    bool IsCleared(int i) => SaveSystem.IsCleared(worlds[i].sceneName);
    bool CanDeploy(int i) => IsUnlocked(i) && !string.IsNullOrEmpty(worlds[i].sceneName);

    void Back()
    {
        if (leaving) return;
        leaving = true;
        StartCoroutine(MenuShared.FadeAndLoad(fade, mainMenuScene));
    }
}
