using UnityEngine;

// The view out of the ship's window: the planet turns underneath, clouds drift a little faster,
// and the star sphere slowly rolls past, so it feels like the ship is in orbit.
// Show(id) swaps the planet's look (surface texture, night lights, atmosphere and cloud colour).
public class PlanetView : MonoBehaviour
{
    [System.Serializable]
    public class PlanetLook
    {
        public string id;
        public Texture2D surface;
        public Texture2D nightLights;
        public Color atmosphere = new Color(1f, 0.6f, 0.35f);
        public Color clouds = new Color(1f, 1f, 1f, 0.6f);
    }

    [SerializeField] Transform planet;
    [SerializeField] Transform clouds;
    [SerializeField] Transform stars;
    [SerializeField] Renderer planetRenderer;
    [SerializeField] Renderer atmosphereRenderer;
    [SerializeField] Renderer cloudRenderer;

    [Header("Orbit motion (degrees per second)")]
    [SerializeField] float planetSpin = 1.6f;
    [SerializeField] float cloudSpin = 2.4f;
    [SerializeField] float starDrift = 0.5f;
    [SerializeField] Vector3 orbitAxis = new Vector3(0.15f, 1f, 0.1f);

    [SerializeField] PlanetLook[] looks;

    void Update()
    {
        float dt = Time.deltaTime;
        if (planet) planet.Rotate(orbitAxis.normalized, planetSpin * dt, Space.World);
        if (clouds) clouds.Rotate(orbitAxis.normalized, cloudSpin * dt, Space.World);
        if (stars) stars.Rotate(orbitAxis.normalized, starDrift * dt, Space.World);
    }

    public void Show(string id)
    {
        foreach (PlanetLook look in looks)
        {
            if (look.id != id) continue;
            Material surface = planetRenderer.material;
            surface.SetTexture("_BaseMap", look.surface);
            surface.SetTexture("_EmissionMap", look.nightLights);
            atmosphereRenderer.material.SetColor("_Color", look.atmosphere);
            cloudRenderer.material.SetColor("_BaseColor", look.clouds);
            return;
        }
    }
}
