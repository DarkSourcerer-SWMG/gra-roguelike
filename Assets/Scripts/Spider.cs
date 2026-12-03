using StarterAssets;
using System.Collections;
using UnityEngine;
using UnityEngine.AI;

public class Spider : Enemy
{
    [Header("Movement Bursts")]
    [SerializeField] float burstDistance = 4f;
    [SerializeField] float wanderAngle = 60;
    [SerializeField] Vector2 burstDuration = new Vector2(0.4f, 0.9f);
    [SerializeField] Vector2 pauseDuration = new Vector2(0.3f, 1.2f);

    [Header("Leap Attack")]
    [SerializeField] int damage = 1;
    [SerializeField] int leapRange = 5;
    [SerializeField] float leapWindup = 0.4f;
    [SerializeField] float leapDuration = 0.6f;
    [SerializeField] float leapHeight = 1.5f;
    [SerializeField] float landShortOfPlayer = 0.8f;
    [SerializeField] float hitRadius = 1.2f;
    [SerializeField] float leapCooldown = 2f;
    [SerializeField] AudioClip[] leapSounds;
    Animator animator;

    float nextLeapTime;

    protected override void Awake()
    {
        base.Awake();
        animator = GetComponentInChildren<Animator>();
    }

    protected override void Start()
    {
        base.Start();
        StartCoroutine(BehaviourLoop());
    }

    private void Update()
    {
        float speed = agent.enabled ? agent.velocity.magnitude : 0;
        animator.SetFloat("Speed", speed);
    }

    IEnumerator BehaviourLoop()
    {
        while (player)
        {
            if (CanLeap())
            {
                yield return Leap();
            }
            else
            {
                yield return Burst();
            }
            yield return new WaitForSeconds(Random.Range(pauseDuration.x, pauseDuration.y));
        }
    }

    IEnumerator Burst()
    {
        Vector3 direction = Quaternion.AngleAxis(Random.Range(-wanderAngle, wanderAngle), Vector3.up) * DirectionToPlayer();
        float distance = Mathf.Min(burstDistance, DistanceToPlayer());

        agent.isStopped = false;
        agent.SetDestination(transform.position + direction * distance);

        float endTime = Time.time + Random.Range(burstDuration.x, burstDuration.y);
        while(Time.time < endTime && !CanLeap())
        {
            yield return null;
        }

        agent.isStopped = true;
        agent.velocity = Vector3.zero;
    }

    IEnumerator Leap()
    {
        agent.isStopped = true;
        agent.velocity = Vector3.zero;
        transform.rotation = Quaternion.LookRotation(DirectionToPlayer());
        animator.SetTrigger("Attack");
        SoundFX.Play(leapSounds, transform.position, 0.7f, 0.12f);

        yield return new WaitForSeconds(leapWindup);
        if (!player) yield break;

        Vector3 start = transform.position;
        Vector3 target = player.transform.position - DirectionToPlayer() * landShortOfPlayer;

        agent.enabled = false;
        bool hasHit = false;

        for(float t = 0f; t<1f; t += Time.deltaTime / leapDuration)
        {
            Vector3 position = Vector3.Lerp(start, target, t);
            position.y += Mathf.Sin(t * Mathf.PI) * leapHeight;
            transform.position = position;

            if(!hasHit && player && DistanceToPlayer() <= hitRadius)
            {
                hasHit = true;
                DamagePlayer(damage);
            }

            yield return null;
        }

        if (NavMesh.SamplePosition(target,out NavMeshHit hit, 2f, NavMesh.AllAreas))
        {
            transform.position = hit.position;
        }

        agent.enabled = true;
        nextLeapTime = Time.time + leapCooldown;
    }

    bool CanLeap()
    {
        return player && Time.time >= nextLeapTime && DistanceToPlayer() <= leapRange;
    }
}
