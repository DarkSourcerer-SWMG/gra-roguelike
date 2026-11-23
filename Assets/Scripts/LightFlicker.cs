using UnityEngine;

// Failing-lamp flicker: noisy intensity with occasional short dropouts.
// Optionally dims the emissive bulb mesh along with the light.
public class LightFlicker : MonoBehaviour
{
    [SerializeField] Light lightSource;
    [SerializeField] Renderer bulb;
    [SerializeField] float flickerSpeed = 9f;
    [SerializeField, Range(0f, 1f)] float minBrightness = 0.35f;
    [SerializeField, Range(0f, 1f)] float dropoutChance = 0.6f;   // dropouts per second
    [SerializeField] Vector2 dropoutDuration = new Vector2(0.05f, 0.35f);

    static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

    float baseIntensity;
    Color baseEmission;
    float seed;
    float dropoutUntil;
    MaterialPropertyBlock block;

    private void Awake()
    {
        if (!lightSource) lightSource = GetComponent<Light>();
        baseIntensity = lightSource ? lightSource.intensity : 1f;
        if (bulb)
        {
            block = new MaterialPropertyBlock();
            baseEmission = bulb.sharedMaterial.GetColor(EmissionColor);
        }
        seed = Random.value * 100f;
    }

    private void Update()
    {
        if (Time.time >= dropoutUntil && Random.value < dropoutChance * Time.deltaTime)
            dropoutUntil = Time.time + Random.Range(dropoutDuration.x, dropoutDuration.y);

        float brightness = Time.time < dropoutUntil
            ? 0.05f
            : Mathf.Lerp(minBrightness, 1f, Mathf.PerlinNoise(seed, Time.time * flickerSpeed));

        if (lightSource) lightSource.intensity = baseIntensity * brightness;
        if (bulb)
        {
            block.SetColor(EmissionColor, baseEmission * brightness);
            bulb.SetPropertyBlock(block);
        }
    }
}
