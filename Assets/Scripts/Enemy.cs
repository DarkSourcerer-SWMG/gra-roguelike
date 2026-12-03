using StarterAssets;
using System.Collections;
using UnityEngine;
using UnityEngine.AI;

public class Enemy : MonoBehaviour
{

    protected FirstPersonController player;
    protected NavMeshAgent agent;
    protected PlayerHealth playerHealth;

    public bool IsDead { get; private set; }

    // Plays the green teleport effect when spawned (the boss has its own entrance)
    public virtual bool TeleportsIn => true;

    // Bodies drop to the floor when killed. Enemies whose death animation already handles that
    // (like the hanging boss) turn this off.
    protected virtual bool DropBodyOnDeath => true;

    protected virtual void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
    }
    protected virtual void Start()
    {
        player = FindFirstObjectByType<FirstPersonController>();
        playerHealth = player.GetComponent<PlayerHealth>();
    }

    protected float DistanceToPlayer() =>
        Vector3.Distance(transform.position,player.transform.position);
    protected void DamagePlayer(int ammount) => 
        playerHealth?.TakeDamage(ammount, transform.position);

    protected Vector3 DirectionToPlayer()
    {
        Vector3 direction = player.transform.position - transform.position;
        direction.y = 0f;
        return direction.normalized;
    }

    // Stops the AI and leaves the body in the level. Plays the "Die" animation when the enemy's
    // Animator has that trigger; otherwise the body freezes and drops to the floor.
    public virtual void Die()
    {
        if (IsDead) return;
        IsDead = true;

        StopAllCoroutines();
        if (agent) agent.enabled = false;
        foreach (Collider col in GetComponentsInChildren<Collider>()) col.enabled = false;

        Animator animator = GetComponentInChildren<Animator>();
        bool hasDeathAnimation = animator && HasTrigger(animator, "Die");
        if (hasDeathAnimation) animator.SetTrigger("Die");
        else if (animator) animator.enabled = false;

        if (DropBodyOnDeath) StartCoroutine(FallToGround(tumble: !hasDeathAnimation));
        enabled = false;   // stops Update; the fall coroutine keeps running
    }

    // Drops the body onto the floor below it (e.g. a hovering robot, or a spider killed mid-leap)
    IEnumerator FallToGround(bool tumble)
    {
        Renderer[] renderers = GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) yield break;
        if (!Physics.Raycast(transform.position + Vector3.up * 0.5f, Vector3.down, out RaycastHit hit, 50f,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) yield break;

        float bottom = float.MaxValue;
        foreach (Renderer r in renderers) bottom = Mathf.Min(bottom, r.bounds.min.y);
        float drop = bottom - hit.point.y;
        if (drop < 0.02f) yield break;

        Quaternion start = transform.rotation;
        Quaternion end = tumble ? start * Quaternion.Euler(Random.Range(-25f, 25f), 0f, Random.Range(-25f, 25f)) : start;
        float fallen = 0f, speed = 0f;
        while (fallen < drop)
        {
            speed += 20f * Time.deltaTime;
            float step = Mathf.Min(speed * Time.deltaTime, drop - fallen);
            transform.position += Vector3.down * step;
            fallen += step;
            transform.rotation = Quaternion.Slerp(start, end, fallen / drop);
            yield return null;
        }
    }

    static bool HasTrigger(Animator animator, string name)
    {
        foreach (AnimatorControllerParameter parameter in animator.parameters)
            if (parameter.type == AnimatorControllerParameterType.Trigger && parameter.name == name) return true;
        return false;
    }
}
