using UnityEngine;

public class EnemyProjectile : MonoBehaviour
{
    [SerializeField] float speed = 12f;
    [SerializeField] float radius = 0.1f;
    [SerializeField] float lifetime = 5f;
    [SerializeField] GameObject impactVFX;

    int damage = 1;
    Vector3 origin;   // where the shot came from (for the damage direction indicator)

    public void Launch(int damage, Vector3 origin)
    {
        this.damage = damage;
        this.origin = origin;
    }

    void Start()
    {
        Destroy(gameObject, lifetime);
    }

    void Update()
    {
        float step = speed * Time.deltaTime;

        // Sphere cast along this frame's path so a fast bullet can't skip through thin walls
        if (Physics.SphereCast(transform.position, radius, transform.forward, out RaycastHit hit, step,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
            && !hit.collider.GetComponentInParent<Enemy>())   // fly through other enemies
        {
            Hit(hit);
            return;
        }

        transform.position += transform.forward * step;
    }

    void Hit(RaycastHit hit)
    {
        Destroy(gameObject);

        if (impactVFX)
        {
            Instantiate(impactVFX, hit.point, Quaternion.LookRotation(hit.normal));
        }

        PlayerHealth playerHealth = hit.collider.GetComponentInParent<PlayerHealth>();
        if (playerHealth)
        {
            playerHealth.TakeDamage(damage, origin);
        }
    }
}
