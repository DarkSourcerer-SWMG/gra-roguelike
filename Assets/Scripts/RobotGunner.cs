using System.Collections;
using UnityEngine;
using UnityEngine.AI;

public class RobotGunner : Enemy
{
    [Header("Shooting")]
    [SerializeField] int damage = 1;
    [SerializeField] float attackRange = 15f;
    [SerializeField] float fireCooldown = 2f;
    [SerializeField] float ShotDelay = 0.33f;
    [SerializeField] float shootRecovery = 0.67f;
    [SerializeField] Transform muzzle;
    [SerializeField] EnemyProjectile projectilePrefab;
    [SerializeField] float aimHeight = 1.2f;   // aim at the player's chest, not their feet
    [SerializeField] float aimSpread = 2f;     // degrees of random inaccuracy
    [SerializeField] AudioClip[] shootSounds;

    [Header("Movement")]
    [SerializeField] float preferredDistance = 8f;
    [SerializeField] float strafeAngle = 35f;
    [SerializeField] float turnSpeed = 360f;

    Animator animator;
    float nextFireTime;
    float nextStrafeTime;
    float shootEndTime;
    bool isShooting;

    protected override void Awake()
    {
        base.Awake();
        animator = GetComponentInChildren<Animator>();
        agent.updateRotation = false;
    }

    protected override void Start()
    {
        base.Start();
        nextFireTime = Time.time + Random.Range(0.5f, fireCooldown);
    }

    private void Update()
    {
        if (IsDead || !player) return;

        UpdateAnimator();

        if (isShooting)
        {
            TurnTowards(DirectionToPlayer());
            if(Time.time < shootEndTime) return;

            agent.isStopped = false;
            isShooting = false;
            nextFireTime = Time.time + fireCooldown;
        }

        if(DistanceToPlayer() > attackRange || !CanSeePlayer())
        {
            agent.SetDestination(player.transform.position);
            FaceMovement();
            return;
        }

        TurnTowards(DirectionToPlayer());

        if(Time.time >= nextFireTime)
        {
            StartCoroutine(Shoot());
        }
        else if(Time.time >= nextStrafeTime)
        {
            PickStrafePoint();
        }
    }

    IEnumerator Shoot()
    {
        isShooting = true;
        shootEndTime = Time.time + ShotDelay + shootRecovery;
        agent.isStopped = true;
        agent.velocity = Vector3.zero;
        animator.SetTrigger("Shoot");

        yield return new WaitForSeconds(ShotDelay);
        if (player) FireProjectile();
    }

    void FireProjectile()
    {
        Vector3 target = player.transform.position + Vector3.up * aimHeight;
        Quaternion aim = Quaternion.LookRotation(target - muzzle.position);
        Quaternion spread = Quaternion.Euler(Random.Range(-aimSpread, aimSpread), Random.Range(-aimSpread, aimSpread), 0f);

        EnemyProjectile projectile = Instantiate(projectilePrefab, muzzle.position, aim * spread);
        projectile.Launch(damage, transform.position);
        SoundFX.Play(shootSounds, muzzle.position, 0.7f);
    }

    void PickStrafePoint()
    {
        nextStrafeTime = Time.time + Random.Range(1.5f, 3f);

        Vector3 fromPlayer = transform.position - player.transform.position;
        fromPlayer.y = 0f;
        float side = Random.value < 0.5f ? -1f : 1f;
        Vector3 direction = Quaternion.AngleAxis(side * strafeAngle, Vector3.up) * fromPlayer.normalized;
        Vector3 target = player.transform.position + direction * preferredDistance;

        if(NavMesh.SamplePosition(target, out NavMeshHit hit, 2f, NavMesh.AllAreas))
        {
            agent.SetDestination(hit.position);
        }
    }

    bool CanSeePlayer()
    {
        Vector3 eye = transform.position + Vector3.up * 1.6f;
        Vector3 toPlayer = (player.transform.position + Vector3.up) - eye;

        if (Physics.Raycast(eye, toPlayer.normalized, out RaycastHit hit, toPlayer.magnitude + 0.5f,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            return hit.collider.GetComponentInParent<PlayerHealth>() != null;
        }
        return false;
    }

    void UpdateAnimator()
    {
        Vector3 local = transform.InverseTransformDirection(agent.velocity) / Mathf.Max(agent.speed, 0.01f);
        animator.SetFloat("MoveX", local.x, 0.1f, Time.deltaTime);
        animator.SetFloat("MoveZ", local.z, 0.1f, Time.deltaTime);
    }

    void FaceMovement()
    {
        Vector3 velocity = agent.velocity;
        velocity.y = 0f;
        TurnTowards(velocity.sqrMagnitude > 0.01f ? velocity.normalized : DirectionToPlayer());
    }
    
    void TurnTowards(Vector3 direction)
    {
        if(direction == Vector3.zero)return;
        transform.rotation = Quaternion.RotateTowards(transform.rotation,
            Quaternion.LookRotation(direction), turnSpeed * Time.deltaTime);
    }

    // Death is handled by Enemy.Die(): stops the AI, plays the Death clip and leaves the body.
}
