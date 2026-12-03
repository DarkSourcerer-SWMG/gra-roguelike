using System.Collections;
using UnityEngine;

// Green "beam-in" effect for enemies. A light column and rings appear on the spot while the enemy
// materialises: it shows as a flickering green hologram and stretches up into shape, then turns solid.
// Its AI only starts once it has fully materialised. Played by SpawnPoint and by the boss's summon.
public class EnemyTeleport : MonoBehaviour
{
    [Tooltip("How long the enemy takes to materialise.")]
    [SerializeField] float duration = 0.9f;
    [SerializeField] float lifetime = 2f;
    [SerializeField] Color color = new Color(0.25f, 1f, 0.45f);
    [SerializeField] Material hologramMaterial;

    [Header("Effect parts")]
    [SerializeField] Renderer beam;
    [SerializeField] Renderer[] rings;
    [SerializeField] Light flash;
    [SerializeField] float flashIntensity = 6f;
    [SerializeField] AudioClip[] sounds;
    [SerializeField, Range(0f, 1f)] float volume = 0.7f;

    public float Duration => duration;

    Material beamMaterial;
    Material[] ringMaterials;
    float age;

    // Puts the effect on the enemy and materialises it. Returns false if the enemy opts out (the boss).
    // startAI: false when the caller switches the enemy's AI on itself (the boss drops its minions first).
    public static bool Play(EnemyTeleport prefab, GameObject enemy, bool startAI = true)
    {
        if (!prefab || !enemy) return false;
        Enemy ai = enemy.GetComponent<Enemy>();
        if (ai && !ai.TeleportsIn) return false;

        EnemyTeleport fx = Instantiate(prefab, enemy.transform.position, Quaternion.identity);
        fx.StartCoroutine(fx.Materialise(enemy, ai, startAI));
        return true;
    }

    private void Awake()
    {
        if (beam) beamMaterial = beam.material;
        ringMaterials = new Material[rings.Length];
        for (int i = 0; i < rings.Length; i++) ringMaterials[i] = rings[i].material;
        UpdateEffect();
        SoundFX.Play(sounds, transform.position + Vector3.up, volume, 0.08f);
        Destroy(gameObject, lifetime);
    }

    private void Update()
    {
        age += Time.deltaTime;
        UpdateEffect();
    }

    void UpdateEffect()
    {
        float fadeOut = 1f - Mathf.Clamp01((age - duration) / 0.5f);

        // Column shoots up, then narrows and fades once the enemy is solid
        if (beam)
        {
            float rise = Mathf.Clamp01(age / 0.15f);
            float width = Mathf.Lerp(1.8f, 0.9f, Mathf.Clamp01(age / duration)) * Mathf.Lerp(0.3f, 1f, fadeOut);
            float height = 2.4f * rise;
            beam.transform.localScale = new Vector3(width, height * 0.5f, width);   // the cylinder is 2 m tall
            beam.transform.localPosition = Vector3.up * height * 0.5f;
            float flicker = Random.value < 0.1f ? 0.5f : 1f;
            beamMaterial.SetColor("_BaseColor", color * (2.5f * fadeOut * flicker));
        }

        // Rings ripple out across the floor, one after another
        for (int i = 0; i < rings.Length; i++)
        {
            float t = Mathf.Clamp01((age - i * 0.2f) / 0.7f);
            float size = Mathf.Lerp(0.6f, 3.2f, 1f - (1f - t) * (1f - t));
            rings[i].transform.localScale = new Vector3(size, size, 1f);
            float alpha = t <= 0f ? 0f : (1f - t);
            ringMaterials[i].SetColor("_BaseColor", color * (3f * alpha));
        }

        // Flash peaks when the enemy turns solid
        if (flash)
        {
            float k = age < duration ? age / duration : 1f - Mathf.Clamp01((age - duration) / 0.4f);
            flash.intensity = flashIntensity * k * k;
            flash.color = color;
        }
    }

    IEnumerator Materialise(GameObject enemy, Enemy ai, bool startAI)
    {
        Transform body = enemy.transform;
        Vector3 scale = body.localScale;
        if (ai && startAI) ai.enabled = false;   // its Start() and AI wait until it is solid

        // Every renderer shows the hologram until it materialises
        Renderer[] renderers = enemy.GetComponentsInChildren<Renderer>();
        Material[][] saved = new Material[renderers.Length][];
        Material hologram = new Material(hologramMaterial);
        for (int i = 0; i < renderers.Length; i++)
        {
            saved[i] = renderers[i].sharedMaterials;
            Material[] swap = new Material[saved[i].Length];
            for (int m = 0; m < swap.Length; m++) swap[m] = hologram;
            renderers[i].sharedMaterials = swap;
        }

        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            if (!enemy || (ai && ai.IsDead)) break;
            float k = t / duration;
            // Stretch up from a flat disc with a little overshoot, settling into shape
            float up = Mathf.Max(0.02f, EaseOutBack(k));
            float wide = Mathf.Lerp(1.35f, 1f, k);
            body.localScale = new Vector3(scale.x * wide, scale.y * up, scale.z * wide);

            float flicker = Random.value < 0.2f ? 0.25f : 1f;
            hologram.SetColor("_BaseColor", color * ((1.5f + 2.5f * (1f - k)) * flicker));
            yield return null;
        }

        if (enemy)
        {
            body.localScale = scale;
            for (int i = 0; i < renderers.Length; i++)
                if (renderers[i]) renderers[i].sharedMaterials = saved[i];
        }
        Destroy(hologram);

        if (enemy && ai && startAI && !ai.IsDead) ai.enabled = true;
    }

    static float EaseOutBack(float t)
    {
        const float c = 1.70158f;
        float u = t - 1f;
        return 1f + (c + 1f) * u * u * u + c * u * u;
    }
}
