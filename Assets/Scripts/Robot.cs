using StarterAssets;
using UnityEngine;
using UnityEngine.AI;

public class Robot : Enemy
{
    [SerializeField] int damage = 2;
    [SerializeField] float explodeRange = 1.5f;
    [SerializeField] GameObject explosionVFX;
    
    

    void Update()
    {
        if (!player) return;

        agent.SetDestination(player.transform.position);
        if (DistanceToPlayer() <= explodeRange)
        {
            Explode();
        }
    }

    void Explode()
    {
        DamagePlayer(damage);

        if (explosionVFX)
        {
            GameObject vfx = Instantiate(explosionVFX, transform.position, Quaternion.identity);
        }

        Destroy(gameObject);
    }
}
