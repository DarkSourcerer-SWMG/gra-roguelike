using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Boss health bar across the top of the screen while the boss fight is on. It builds its own
// overlay canvas, fills up as the boss comes down, shows recent damage as a white trail that
// catches up, and fades out after the boss dies. Sits next to EnemyHealth on the boss.
[RequireComponent(typeof(EnemyHealth))]
public class BossHealthBar : MonoBehaviour
{
    [SerializeField] string bossName = "OVERSEER";
    [SerializeField] float width = 760f;
    [SerializeField] float barHeight = 16f;
    [SerializeField] float topMargin = 48f;
    [SerializeField] float fillUpTime = 2f;
    [SerializeField] float trailDelay = 0.4f;
    [SerializeField] float trailSpeed = 0.6f;     // fraction of the bar per second
    [SerializeField] Color fillColor = new Color(0.25f, 0.65f, 1f);
    [SerializeField] Color trailColor = new Color(1f, 1f, 1f, 0.85f);
    [SerializeField] Color frameColor = new Color(1f, 0.75f, 0.25f, 0.8f);   // HUD amber
    [SerializeField] Color backColor = new Color(0f, 0f, 0f, 0.6f);

    EnemyHealth health;
    GameObject canvasObject;
    CanvasGroup group;
    RectTransform fill, trail;
    float shown, trailShown, trailHoldUntil;
    bool dying;

    private void Awake()
    {
        health = GetComponent<EnemyHealth>();
    }

    private void OnEnable() => health.Damaged += OnDamaged;
    private void OnDisable() => health.Damaged -= OnDamaged;

    private void Start()
    {
        BuildUI();
        StartCoroutine(FillUp());
    }

    private void OnDestroy()
    {
        if (canvasObject) Destroy(canvasObject);
    }

    IEnumerator FillUp()
    {
        for (float t = 0f; t < 1f; t += Time.deltaTime / fillUpTime)
        {
            group.alpha = Mathf.Clamp01(t * 3f);
            shown = trailShown = Mathf.Min(t, Fraction);
            yield return null;
        }
        group.alpha = 1f;
        shown = trailShown = Fraction;
    }

    float Fraction => health.MaxHealth > 0 ? Mathf.Clamp01((float)health.CurrentHealth / health.MaxHealth) : 0f;

    void OnDamaged(EnemyHealth _)
    {
        shown = Fraction;
        trailHoldUntil = Time.time + trailDelay;
        if (health.CurrentHealth <= 0 && !dying)
        {
            dying = true;
            StartCoroutine(FadeOut());
        }
    }

    private void Update()
    {
        if (!fill) return;
        if (Time.time >= trailHoldUntil) trailShown = Mathf.MoveTowards(trailShown, shown, trailSpeed * Time.deltaTime);
        trailShown = Mathf.Max(trailShown, shown);
        SetWidth(fill, shown);
        SetWidth(trail, trailShown);
    }

    IEnumerator FadeOut()
    {
        yield return new WaitForSeconds(1.5f);
        for (float t = 1f; t > 0f; t -= Time.deltaTime / 1f)
        {
            group.alpha = t;
            yield return null;
        }
        Destroy(canvasObject);
    }

    static void SetWidth(RectTransform bar, float fraction)
    {
        bar.anchorMax = new Vector2(fraction, 1f);
    }

    // ---------------- UI ----------------

    void BuildUI()
    {
        canvasObject = new GameObject("Boss Health Bar", typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        group = canvasObject.GetComponent<CanvasGroup>();
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;

        RectTransform panel = NewRect("Panel", canvasObject.transform);
        panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 1f);
        panel.pivot = new Vector2(0.5f, 1f);
        panel.anchoredPosition = new Vector2(0f, -topMargin);
        panel.sizeDelta = new Vector2(width, barHeight + 34f);

        Text label = NewRect("Name", panel).gameObject.AddComponent<Text>();
        RectTransform labelRect = label.rectTransform;
        labelRect.anchorMin = new Vector2(0f, 1f);
        labelRect.anchorMax = new Vector2(1f, 1f);
        labelRect.pivot = new Vector2(0.5f, 1f);
        labelRect.sizeDelta = new Vector2(0f, 28f);
        label.text = bossName.ToUpperInvariant();
        label.font = MonospaceFont();
        label.fontSize = 22;
        label.alignment = TextAnchor.LowerLeft;
        label.color = frameColor;

        // Frame (amber) with the dark background inside it
        RectTransform frame = NewRect("Frame", panel);
        frame.anchorMin = new Vector2(0f, 0f);
        frame.anchorMax = new Vector2(1f, 0f);
        frame.pivot = new Vector2(0.5f, 0f);
        frame.sizeDelta = new Vector2(4f, barHeight + 4f);
        frame.gameObject.AddComponent<Image>().color = frameColor;

        RectTransform back = NewRect("Back", frame);
        Stretch(back, 2f);
        back.gameObject.AddComponent<Image>().color = backColor;

        trail = NewRect("Trail", back);
        Stretch(trail, 0f);
        trail.gameObject.AddComponent<Image>().color = trailColor;

        fill = NewRect("Fill", back);
        Stretch(fill, 0f);
        fill.gameObject.AddComponent<Image>().color = fillColor;

        SetWidth(fill, 0f);
        SetWidth(trail, 0f);
    }

    static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    static void Stretch(RectTransform rect, float inset)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0f, 0.5f);
        rect.offsetMin = new Vector2(inset, inset);
        rect.offsetMax = new Vector2(-inset, -inset);
    }

    // Same OS monospace font as the rest of the HUD
    static Font MonospaceFont()
    {
        Font font = Font.CreateDynamicFontFromOSFont(new[] { "Consolas", "Lucida Console", "Courier New" }, 32);
        return font ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
    }
}
