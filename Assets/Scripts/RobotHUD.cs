using UnityEngine;
using UnityEngine.UI;

// Robot-style HUD: health readout, hit marker and directional damage indicator.
// Lives on the Overlay Canvas; finds the player's health on its own.
public class RobotHUD : MonoBehaviour
{
    [SerializeField] RectTransform hudRoot;
    [SerializeField] bool useOSMonospaceFont = true;

    [Header("Health")]
    [SerializeField] Text healthValueText;
    [SerializeField, Range(0f, 1f)] float criticalFraction = 0.3f;

    [Header("Damage")]
    [SerializeField] Image damageFlash;
    [SerializeField] Image[] damageArcs;
    [SerializeField] float arcDuration = 1.2f;
    [SerializeField] float flashDuration = 0.5f;
    [SerializeField] float glitchDuration = 0.25f;
    [SerializeField] RectTransform scanlines;

    [Header("Hit Marker")]
    [SerializeField] Image hitMarker;
    [SerializeField] Color hitColor = new Color(1f, 0.75f, 0.25f);
    [SerializeField] Color killColor = new Color(1f, 0.2f, 0.12f);
    [SerializeField] float hitDuration = 0.2f;
    [SerializeField] float killDuration = 0.4f;
    [SerializeField] AudioClip[] hitSounds;
    [SerializeField] AudioClip[] killSounds;

    [Header("Readouts")]
    [SerializeField] Text contactsText;
    [SerializeField] Text weaponText;

    const float ReadoutInterval = 0.5f;

    PlayerHealth playerHealth;
    Camera cam;
    float[] arcTimers;
    float flashTimer, glitchTimer, hitTimer, hitLength, readoutTimer;
    Vector2 hudRootPosition;

    private void Awake()
    {
        arcTimers = new float[damageArcs.Length];
        if (hudRoot) hudRootPosition = hudRoot.anchoredPosition;
        if (useOSMonospaceFont) ApplyMonospaceFont();
        SetAlpha(damageFlash, 0f);
        SetAlpha(hitMarker, 0f);
        foreach (Image arc in damageArcs) SetAlpha(arc, 0f);
    }

    private void OnEnable() => EnemyHealth.Hit += OnEnemyHit;
    private void OnDisable()
    {
        EnemyHealth.Hit -= OnEnemyHit;
        if (playerHealth) playerHealth.Damaged -= OnPlayerDamaged;
    }

    private void Start()
    {
        cam = Camera.main;
        playerHealth = FindFirstObjectByType<PlayerHealth>();
        if (playerHealth) playerHealth.Damaged += OnPlayerDamaged;
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        UpdateHealth();
        UpdateDamage(dt);
        UpdateHitMarker(dt);

        readoutTimer -= dt;
        if (readoutTimer <= 0f)
        {
            readoutTimer = ReadoutInterval;
            UpdateReadouts();
        }
    }

    void UpdateHealth()
    {
        if (!playerHealth || !healthValueText) return;
        float fraction = Mathf.Clamp01((float)playerHealth.CurrentHealth / playerHealth.MaxHealth);
        healthValueText.text = $"{Mathf.RoundToInt(fraction * 100f):000}%";
        healthValueText.color = fraction <= criticalFraction ? killColor : hitColor;
    }

    void OnPlayerDamaged(Vector3 source)
    {
        flashTimer = flashDuration;
        glitchTimer = glitchDuration;

        if (!cam) return;
        Vector3 toSource = source - cam.transform.position;
        toSource.y = 0f;
        if (toSource.sqrMagnitude < 0.01f) return;   // no known direction: flash only

        Vector3 forward = cam.transform.forward;
        forward.y = 0f;
        float angle = Vector3.SignedAngle(forward, toSource, Vector3.up);

        int slot = 0;   // reuse the arc that has the least time left
        for (int i = 1; i < arcTimers.Length; i++)
            if (arcTimers[i] < arcTimers[slot]) slot = i;
        arcTimers[slot] = arcDuration;
        damageArcs[slot].rectTransform.localRotation = Quaternion.Euler(0f, 0f, -angle);
    }

    void UpdateDamage(float dt)
    {
        flashTimer = Mathf.Max(0f, flashTimer - dt);
        SetAlpha(damageFlash, flashTimer / flashDuration * 0.35f);

        for (int i = 0; i < damageArcs.Length; i++)
        {
            arcTimers[i] = Mathf.Max(0f, arcTimers[i] - dt);
            SetAlpha(damageArcs[i], Mathf.Clamp01(arcTimers[i] / arcDuration * 1.5f));
        }

        // short glitch: the whole HUD and the scanlines jitter
        glitchTimer = Mathf.Max(0f, glitchTimer - dt);
        Vector2 jitter = glitchTimer > 0f ? new Vector2(Random.Range(-6f, 6f), Random.Range(-3f, 3f)) : Vector2.zero;
        if (hudRoot) hudRoot.anchoredPosition = hudRootPosition + jitter;
        if (scanlines) scanlines.anchoredPosition = glitchTimer > 0f ? new Vector2(0f, Random.Range(-8f, 8f)) : Vector2.zero;
    }

    void OnEnemyHit(bool killed)
    {
        SoundFX.Play(killed ? killSounds : hitSounds, killed ? 0.5f : 0.35f, 0.03f);
        hitLength = killed ? killDuration : hitDuration;
        hitTimer = hitLength;
        if (hitMarker) hitMarker.color = killed ? killColor : hitColor;
    }

    void UpdateHitMarker(float dt)
    {
        if (!hitMarker) return;
        hitTimer = Mathf.Max(0f, hitTimer - dt);
        float t = hitLength > 0f ? hitTimer / hitLength : 0f;
        SetAlpha(hitMarker, t);
        float punch = hitLength >= killDuration ? 1.5f : 1.2f;
        hitMarker.rectTransform.localScale = Vector3.one * Mathf.Lerp(1f, punch, t * t);
    }

    void UpdateReadouts()
    {
        if (contactsText)
        {
            int contacts = 0;
            foreach (Enemy enemy in FindObjectsByType<Enemy>(FindObjectsSortMode.None))
                if (!enemy.IsDead) contacts++;
            contactsText.text = $"CONTACTS: {contacts:00}";
            contactsText.color = contacts > 0 ? killColor : hitColor;
        }
        if (weaponText)
        {
            Weapon weapon = FindFirstObjectByType<Weapon>();
            weaponText.text = "ARM: " + (weapon ? weapon.name.Replace("(Clone)", "").Trim().ToUpperInvariant() : "NONE");
        }
    }

    void ApplyMonospaceFont()
    {
        Font font = Font.CreateDynamicFontFromOSFont(new[] { "Consolas", "Lucida Console", "Courier New" }, 32);
        if (!font) return;
        foreach (Text text in GetComponentsInChildren<Text>(true)) text.font = font;
    }

    static void SetAlpha(Graphic graphic, float alpha)
    {
        if (!graphic) return;
        Color c = graphic.color;
        c.a = alpha;
        graphic.color = c;
    }
}
