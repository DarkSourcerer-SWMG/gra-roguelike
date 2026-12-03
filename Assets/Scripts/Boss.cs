using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// Hanging sphere boss (Models/Boss/SK_Boss.fbx). Drops down from the ceiling, then alternates between
// a laser fired from its eye and dropping minions out of the hatches underneath.
// Animator triggers: "Attack", "Summon" and "Die" (Die is set by Enemy.Die()).
[DefaultExecutionOrder(110)]   // after BossAim, so the laser starts from the aimed eye
public class Boss : Enemy
{
    [Header("Rig")]
    [SerializeField] BossAim aim;
    [SerializeField] Transform[] hatchPoints;
    [SerializeField] Light eyeLight;

    [Header("Behaviour")]
    [Tooltip("Length of the Spawn clip; the boss does nothing until it has come down.")]
    [SerializeField] float spawnDuration = 4f;
    [SerializeField] Vector2 pauseBetweenAttacks = new Vector2(1.5f, 3f);
    [SerializeField, Range(0f, 1f)] float summonChance = 0.35f;
    [Tooltip("Degrees per second the eye turns toward the player.")]
    [SerializeField] float trackSpeed = 60f;
    [Tooltip("Aim at the player's chest, not their feet.")]
    [SerializeField] float aimHeight = 1f;

    [Header("Laser")]
    [SerializeField] LineRenderer laser;
    [Tooltip("These three match the Attack clip: charge 0-1.2 s, beam 1.2-3.8 s, cool down 3.8-5 s.")]
    [SerializeField] float chargeTime = 1.2f;
    [SerializeField] float fireTime = 2.6f;
    [SerializeField] float recoverTime = 1.2f;
    [Tooltip("The aim stops moving this long before the beam fires, so the player can dodge.")]
    [SerializeField] float lockOnTime = 0.3f;
    [Tooltip("Degrees per second the beam follows the player while firing. Lower = easier to outrun.")]
    [SerializeField] float beamTrackSpeed = 20f;
    [SerializeField] float telegraphWidth = 0.04f;
    [SerializeField] float beamWidth = 0.4f;
    [SerializeField] float range = 60f;
    [SerializeField] int damage = 1;
    [SerializeField] float damageInterval = 0.35f;
    [SerializeField] GameObject impactVFX;
    [SerializeField] float impactInterval = 0.1f;
    [SerializeField] Color telegraphColor = new Color(0.1f, 0.35f, 1f, 0.6f);
    [SerializeField] Color beamColor = new Color(0.35f, 0.75f, 1f, 1f);

    [Header("Summon")]
    [SerializeField] GameObject[] minionPrefabs;
    [SerializeField] EnemyTeleport teleportEffect;
    [SerializeField] int minionsPerSummon = 3;
    [SerializeField] int maxMinions = 5;
    [Tooltip("Length of the Summon clip.")]
    [SerializeField] float summonDuration = 2.5f;
    [Tooltip("When the hatches are open in the Summon clip.")]
    [SerializeField] float hatchOpenTime = 0.7f;
    [Tooltip("How long a minion hangs in the hatch materialising before it drops.")]
    [SerializeField] float minionTeleportTime = 0.3f;
    [SerializeField] float minionDropTime = 0.45f;

    [Header("Sounds")]
    [SerializeField] AudioClip[] spawnSounds;
    [SerializeField] AudioClip chargeSound;
    [SerializeField] AudioClip[] fireSounds;
    [Tooltip("Plays on a loop while the beam is on.")]
    [SerializeField] AudioSource beamLoop;
    [SerializeField] AudioClip[] summonSounds;
    [SerializeField] AudioClip[] deathSounds;
    [SerializeField] AudioClip[] crashSounds;
    [Tooltip("When the sphere hits the floor in the Death clip.")]
    [SerializeField] float crashTime = 1.1f;

    [Header("Level end")]
    [Tooltip("Seconds after the boss dies before \"SECTOR CLEARED\" shows and the game returns to the hub.")]
    [SerializeField] float returnDelay = 5f;

    enum LaserMode { Off, Telegraph, Firing }

    readonly List<Enemy> minions = new();
    LaserMode laserMode;
    Animator animator;
    float eyeLightBase;
    float nextDamageTime, nextImpactTime;

    public override bool TeleportsIn => false;          // it comes down from the ceiling instead
    protected override bool DropBodyOnDeath => false;   // the Death clip drops it

    protected override void Awake()
    {
        base.Awake();
        animator = GetComponentInChildren<Animator>();
        if (eyeLight) eyeLightBase = eyeLight.intensity;
        if (laser) laser.enabled = false;
    }

    protected override void Start()
    {
        base.Start();
        aim.TurnSpeed = trackSpeed;
        SoundFX.Play(spawnSounds, transform.position + Vector3.up * 8f, 1f, 0.03f, 60f);
        StartCoroutine(Fight());
    }

    private void Update()
    {
        if (player) aim.TargetPoint = player.transform.position + Vector3.up * aimHeight;
    }

    IEnumerator Fight()
    {
        yield return new WaitForSeconds(spawnDuration);
        aim.Tracking = true;

        while (player)
        {
            yield return new WaitForSeconds(Random.Range(pauseBetweenAttacks.x, pauseBetweenAttacks.y));

            minions.RemoveAll(m => !m || m.IsDead);
            bool canSummon = minionPrefabs.Length > 0 && hatchPoints.Length > 0 && minions.Count < maxMinions;

            if (canSummon && Random.value < summonChance) yield return Summon();
            else yield return Laser();
        }
    }

    // ---------------- Laser ----------------

    IEnumerator Laser()
    {
        animator.SetTrigger("Attack");

        // Charge: thin aiming line follows the player, then locks just before firing
        laserMode = LaserMode.Telegraph;
        SoundFX.Play(chargeSound, aim.MuzzlePosition, 1f, 0f, 60f);
        StartCoroutine(LightTo(eyeLightBase * 4f, chargeTime));
        yield return new WaitForSeconds(chargeTime - lockOnTime);
        aim.TurnSpeed = 0f;
        yield return new WaitForSeconds(lockOnTime);

        // Fire: full beam that slowly drags toward the player
        laserMode = LaserMode.Firing;
        aim.TurnSpeed = beamTrackSpeed;
        if (eyeLight) eyeLight.intensity = eyeLightBase * 6f;
        SoundFX.Play(fireSounds, aim.MuzzlePosition, 1f, 0.03f, 60f);
        if (beamLoop) beamLoop.Play();
        yield return new WaitForSeconds(fireTime);

        laserMode = LaserMode.Off;
        if (beamLoop) beamLoop.Stop();
        aim.TurnSpeed = trackSpeed;
        yield return LightTo(eyeLightBase, recoverTime);
    }

    private void LateUpdate()
    {
        if (!laser) return;
        if (laserMode == LaserMode.Off)
        {
            laser.enabled = false;
            return;
        }

        Vector3 origin = aim.MuzzlePosition;
        Vector3 direction = aim.Forward;
        bool didHit = FirstHit(origin, direction, out RaycastHit hit);
        Vector3 end = didHit ? hit.point : origin + direction * range;

        bool firing = laserMode == LaserMode.Firing;
        float width = firing ? beamWidth * (1f + 0.15f * Mathf.Sin(Time.time * 60f)) : telegraphWidth;
        Color color = firing ? beamColor : telegraphColor;

        laser.enabled = true;
        laser.SetPosition(0, origin);
        laser.SetPosition(1, end);
        laser.startWidth = laser.endWidth = width;
        laser.startColor = laser.endColor = color;

        if (!firing || !didHit) return;

        if (impactVFX && Time.time >= nextImpactTime)
        {
            Instantiate(impactVFX, hit.point, Quaternion.LookRotation(hit.normal));
            nextImpactTime = Time.time + impactInterval;
        }

        PlayerHealth target = hit.collider.GetComponentInParent<PlayerHealth>();
        if (target && Time.time >= nextDamageTime)
        {
            target.TakeDamage(damage, origin);
            nextDamageTime = Time.time + damageInterval;
        }
    }

    // Closest thing the beam touches, ignoring the boss itself and other enemies
    bool FirstHit(Vector3 origin, Vector3 direction, out RaycastHit closest)
    {
        closest = default;
        float best = float.MaxValue;
        foreach (RaycastHit h in Physics.RaycastAll(origin, direction, range, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            if (h.distance >= best || h.collider.GetComponentInParent<Enemy>()) continue;
            best = h.distance;
            closest = h;
        }
        return best < float.MaxValue;
    }

    // ---------------- Summon ----------------

    IEnumerator Summon()
    {
        animator.SetTrigger("Summon");
        SoundFX.Play(summonSounds, transform.position + Vector3.up * 4f, 1f, 0.05f, 50f);
        yield return new WaitForSeconds(hatchOpenTime);

        int count = Mathf.Min(minionsPerSummon, maxMinions - minions.Count);
        const float gap = 0.12f;
        for (int i = 0; i < count; i++)
        {
            Transform hatch = hatchPoints[i % hatchPoints.Length];
            GameObject prefab = minionPrefabs[Random.Range(0, minionPrefabs.Length)];
            StartCoroutine(DropMinion(prefab, hatch.position));
            yield return new WaitForSeconds(gap);
        }

        yield return new WaitForSeconds(Mathf.Max(0f, summonDuration - hatchOpenTime - count * gap));
    }

    // Spawns a minion on the NavMesh under the hatch, beams it in inside the hatch, drops it to the
    // floor and only then switches its AI on.
    IEnumerator DropMinion(GameObject prefab, Vector3 from)
    {
        if (!Physics.Raycast(from, Vector3.down, out RaycastHit floor, 30f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            yield break;
        if (!NavMesh.SamplePosition(floor.point, out NavMeshHit navHit, 3f, NavMesh.AllAreas))
            yield break;

        Vector3 landing = navHit.position;
        Vector3 away = landing - transform.position;
        away.y = 0f;
        Quaternion facing = away.sqrMagnitude > 0.01f ? Quaternion.LookRotation(away) : Quaternion.identity;

        // Created on the NavMesh so its agent starts cleanly, then lifted up to the hatch
        GameObject go = Instantiate(prefab, landing, facing);
        Enemy minion = go.GetComponent<Enemy>();
        NavMeshAgent agent = go.GetComponent<NavMeshAgent>();
        if (minion)
        {
            minion.enabled = false;   // Start() (and its AI) waits until it is enabled again
            minions.Add(minion);
        }
        if (agent) agent.enabled = false;

        go.transform.position = from;
        if (EnemyTeleport.Play(teleportEffect, go, startAI: false))
            yield return new WaitForSeconds(minionTeleportTime);

        for (float t = 0f; t < 1f; t += Time.deltaTime / minionDropTime)
        {
            if (!go) yield break;
            go.transform.position = Vector3.Lerp(from, landing, t * t);
            yield return null;
        }
        if (!go || (minion && minion.IsDead)) yield break;

        go.transform.position = landing;
        if (agent) agent.enabled = true;
        if (minion) minion.enabled = true;
    }

    // ---------------- Death ----------------

    public override void Die()
    {
        if (IsDead) return;

        laserMode = LaserMode.Off;
        if (laser) laser.enabled = false;
        if (beamLoop) beamLoop.Stop();
        if (aim) aim.Tracking = false;
        SoundFX.Play(deathSounds, transform.position + Vector3.up * 5.5f, 1f, 0.03f, 70f);

        // Its minions shut down with it
        foreach (Enemy minion in minions)
            if (minion && !minion.IsDead) minion.Die();

        base.Die();   // plays the Death clip, stops coroutines, disables colliders and this script
        if (eyeLight) StartCoroutine(EyeLightDies());
        StartCoroutine(CrashSound());

        // World done: save it (unlocks the next world in the hub) and head back to the ship
        SaveSystem.MarkCleared(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
        SectorCleared.Begin(returnDelay);
    }

    IEnumerator CrashSound()
    {
        yield return new WaitForSeconds(crashTime);
        SoundFX.Play(crashSounds, transform.position + Vector3.up * 2f, 1f, 0.03f, 60f);
    }

    IEnumerator EyeLightDies()
    {
        for (int i = 0; i < 6; i++)
        {
            eyeLight.intensity = Random.Range(0f, eyeLightBase * 3f);
            yield return new WaitForSeconds(Random.Range(0.04f, 0.12f));
        }
        yield return LightTo(0f, 1.5f);
    }

    IEnumerator LightTo(float target, float duration)
    {
        if (!eyeLight) yield break;
        float start = eyeLight.intensity;
        for (float t = 0f; t < 1f; t += Time.deltaTime / duration)
        {
            eyeLight.intensity = Mathf.Lerp(start, target, t);
            yield return null;
        }
        eyeLight.intensity = target;
    }
}
