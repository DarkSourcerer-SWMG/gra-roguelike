# Boss – Unity setup guide

Files in this folder:
- `Boss.blend` – Blender source (model, rig, 5 actions)
- `SK_Boss.fbx` – export for Unity

## What's in the model

A riveted steel sphere hanging from the ceiling by a braided main cable, two taut side cables and four
sagging cables plugged into its sides. It has a blue eye set into the shell (iris + glowing core), torn
holes with exposed wiring, and three hatches underneath.

**Size:** the root sits on the floor. The sphere centre is at **5.5 m**, radius 2 m, and the ceiling mounts are at **10 m**.
So the boss room needs a ~10 m ceiling. You can also scale the prefab, e.g. 0.8 gives an 8 m ceiling.

### Bones you'll use from code

| Bone | Use |
|---|---|
| `Body` | the sphere – rotate it to aim (it turns about its centre, so it stays seated in the collar) |
| `Muzzle` | laser start point, in front of the eye |
| `SpawnPoint_1..3` | under the 3 hatches – where minions drop from |

### Animation clips (30 fps)

| Clip | Length | What happens |
|---|---|---|
| `Spawn` | 4.0 s | drops through the ceiling, bounces on the cable, iris opens |
| `Idle` | 6.0 s (loop) | gentle sway, eye "breathing" |
| `Attack` | 5.0 s | **0–1.2 s** charge (iris squeezes, core pushes out) → **1.2–3.8 s** beam (recoil + vibration) → **3.8–5 s** cool down |
| `Summon` | 2.5 s | shudders, hatches open at **~0.7 s**, close at ~1.9 s |
| `Death` | 4.0 s | cables snap at 0.27 s, sphere falls 3.4 m, bounces, rolls back with the eye staring up; plug cables rip out and dangle |

---

## 1. Import

1. Create `Assets/Models/Boss/` and copy `SK_Boss.fbx` into it.
2. Select it → **Rig** tab → Animation Type **Generic** → Apply.
3. **Animation** tab: the clips are named `Boss|Spawn`, `Boss|Idle` … Rename them to `Spawn`, `Idle`, `Attack`, `Summon`, `Death`.
   Tick **Loop Time** only on `Idle`. Apply.
4. **Materials** tab → **Extract Materials…** into `Assets/Models/Boss/Materials`. Then tweak (URP/Lit):
   - `Boss_Shell`, `Boss_SteelDark`, `Boss_Rivet`, `Boss_Ring`, `Boss_Fins`: Metallic **1**, Smoothness **0.6–0.75**
   - `Boss_Core` (eye): tick **Emission**, colour blue (e.g. 0.1, 0.5, 1) with HDR intensity ~3

## 2. Animator Controller

Create `Assets/Animations/Boss/Boss.controller`:

- Parameters (all **Trigger**): `Attack`, `Summon`, `Die`
- States: `Spawn` (**default**), `Idle`, `Attack`, `Summon`, `Death`. Drag each clip onto its state.
- Transitions:
  - `Spawn → Idle`: Has Exit Time ✔ (0.95), duration 0.2
  - `Idle → Attack`: no exit time, condition `Attack`
  - `Attack → Idle`: Has Exit Time ✔ (0.95)
  - `Idle → Summon`: no exit time, condition `Summon`
  - `Summon → Idle`: Has Exit Time ✔ (0.95)
  - `Any State → Death`: no exit time, condition `Die`, untick *Can Transition To Self*

`Enemy.Die()` already sets the `Die` trigger, so death needs no extra code.

## 3. One change in `Enemy.cs`

`Enemy.Die()` always drops the body to the floor (`FallToGround`). The boss's Death clip already does that,
so the two would fight. Add an opt-out:

```csharp
public bool IsDead { get; private set; }

// Bodies drop to the floor when killed. Enemies whose death animation already handles that
// (like the hanging boss) turn this off.
protected virtual bool DropBodyOnDeath => true;
```

and in `Die()` change the `StartCoroutine(FallToGround(...))` line to:

```csharp
if (DropBodyOnDeath) StartCoroutine(FallToGround(tumble: !hasDeathAnimation));
```

## 4. Scripts

### `BossAim.cs`

This turns the sphere toward the player after the Animator has posed it. It's a separate component
because `Enemy.Die()` disables the Boss script, but this one keeps running so the sphere can ease back
into the death animation instead of snapping.

```csharp
using UnityEngine;

// Turns the boss sphere (the "Body" bone) so its eye looks at a target. Runs after the Animator,
// on top of whatever pose the current clip gives.
[DefaultExecutionOrder(100)]
public class BossAim : MonoBehaviour
{
    [SerializeField] Transform body;
    [SerializeField] Transform muzzle;
    [Tooltip("How fast the aim blends in/out when tracking starts or stops (per second).")]
    [SerializeField] float blendSpeed = 1.5f;

    public bool Tracking { get; set; }
    public Vector3 TargetPoint { get; set; }
    public float TurnSpeed { get; set; } = 60f;   // degrees per second

    public Vector3 MuzzlePosition => muzzle.position;
    public Vector3 Forward => (muzzle.position - body.position).normalized;

    Vector3 aimDirection;
    float weight;

    private void LateUpdate()
    {
        if (!body || !muzzle) return;

        Vector3 animated = (muzzle.position - body.position).normalized;
        if (aimDirection == Vector3.zero) aimDirection = animated;

        if (Tracking)
        {
            Vector3 wanted = (TargetPoint - body.position).normalized;
            aimDirection = Vector3.RotateTowards(aimDirection, wanted, TurnSpeed * Mathf.Deg2Rad * Time.deltaTime, 0f);
        }

        weight = Mathf.MoveTowards(weight, Tracking ? 1f : 0f, blendSpeed * Time.deltaTime);
        if (weight <= 0f)
        {
            aimDirection = animated;
            return;
        }

        Quaternion turn = Quaternion.FromToRotation(animated, aimDirection);
        body.rotation = Quaternion.Slerp(Quaternion.identity, turn, weight) * body.rotation;
    }
}
```

### `Boss.cs`

The fight loop works like this:
1. Wait for the Spawn clip to finish.
2. Repeatedly do one of two attacks:
   - **Laser:** a thin aiming line follows the player, locks on 0.3 s before firing, then a thick beam slowly drags toward the player and deals damage on a timer.
   - **Summon:** drop Spiders from the hatches. Each spider is created on the NavMesh, lifted up to the hatch, falls to the floor, and only then gets its AI switched on.
3. When the boss dies, its minions die with it.

```csharp
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

[DefaultExecutionOrder(110)]   // after BossAim, so the laser starts from the aimed eye
public class Boss : Enemy
{
    [Header("Rig")]
    [SerializeField] BossAim aim;
    [SerializeField] Transform[] hatchPoints;
    [SerializeField] Light eyeLight;

    [Header("Behaviour")]
    [SerializeField] float spawnDuration = 4f;
    [SerializeField] Vector2 pauseBetweenAttacks = new Vector2(1.5f, 3f);
    [SerializeField, Range(0f, 1f)] float summonChance = 0.35f;
    [SerializeField] float trackSpeed = 60f;
    [SerializeField] float aimHeight = 1f;

    [Header("Laser")]
    [SerializeField] LineRenderer laser;
    [SerializeField] float chargeTime = 1.2f;
    [SerializeField] float fireTime = 2.6f;
    [SerializeField] float recoverTime = 1.2f;
    [SerializeField] float lockOnTime = 0.3f;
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
    [SerializeField] int minionsPerSummon = 3;
    [SerializeField] int maxMinions = 5;
    [SerializeField] float summonDuration = 2.5f;
    [SerializeField] float hatchOpenTime = 0.7f;
    [SerializeField] float minionDropTime = 0.45f;

    enum LaserMode { Off, Telegraph, Firing }

    readonly List<Enemy> minions = new();
    LaserMode laserMode;
    Animator animator;
    float eyeLightBase;
    float nextDamageTime, nextImpactTime;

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

    IEnumerator Laser()
    {
        animator.SetTrigger("Attack");

        laserMode = LaserMode.Telegraph;
        StartCoroutine(LightTo(eyeLightBase * 4f, chargeTime));
        yield return new WaitForSeconds(chargeTime - lockOnTime);
        aim.TurnSpeed = 0f;                       // lock on: gives the player a moment to dodge
        yield return new WaitForSeconds(lockOnTime);

        laserMode = LaserMode.Firing;
        aim.TurnSpeed = beamTrackSpeed;
        if (eyeLight) eyeLight.intensity = eyeLightBase * 6f;
        yield return new WaitForSeconds(fireTime);

        laserMode = LaserMode.Off;
        aim.TurnSpeed = trackSpeed;
        yield return LightTo(eyeLightBase, recoverTime);
    }

    private void LateUpdate()
    {
        if (!laser) return;
        if (laserMode == LaserMode.Off) { laser.enabled = false; return; }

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

    IEnumerator Summon()
    {
        animator.SetTrigger("Summon");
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
            minion.enabled = false;   // its Start() and AI wait until it is enabled again
            minions.Add(minion);
        }
        if (agent) agent.enabled = false;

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

    public override void Die()
    {
        if (IsDead) return;

        laserMode = LaserMode.Off;
        if (laser) laser.enabled = false;
        if (aim) aim.Tracking = false;

        foreach (Enemy minion in minions)
            if (minion && !minion.IsDead) minion.Die();

        base.Die();   // plays the Death clip, stops coroutines, disables colliders and this script
        if (eyeLight) StartCoroutine(EyeLightDies());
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
```

## 5. Prefab

1. Create an empty GameObject **Boss** at (0, 0, 0). Drag `SK_Boss` in as a child and name the child **Model**.
2. On **Model**'s Animator: Controller = `Boss.controller`, **Apply Root Motion off**, Culling Mode **Always Animate**.
   On its Skinned Mesh Renderer tick **Update When Offscreen** (the boss moves far from its bind pose).
3. On the **Boss** root add:
   - **Sphere Collider**: Center (0, 5.5, 0), Radius 2.2. The gun raycast needs the collider on the same object as EnemyHealth.
   - **EnemyHealth**: Startinghealth ~60
   - **BossAim**: Body = `Model/…/Body`, Muzzle = `…/Muzzle`
   - **Boss**: Aim = the BossAim component; Hatch Points = `SpawnPoint_1`, `_2`, `_3`; Minion Prefabs = `Spider`; Impact VFX = `Prefabs/VFX/Hit VFX`
4. Add a child **Laser** with a **Line Renderer**:
   - Use World Space ✔, Positions = 2, Corner/End Cap Vertices 4
   - Material `Materials/FX_Spark` (additive, so the colours from the script glow)
   - Cast Shadows Off
   - Drag it into Boss → Laser.
5. Add a **Point Light** as a child of the **Muzzle** bone (blue, range ~10, intensity ~3, no shadows). Drag it into Boss → Eye Light.
6. Save it as `Assets/Prefabs/Enemies/Boss.prefab`.

To use it: put a `SpawnPoint` in a tall room (or directly in a scene) with Boss as its enemy prefab.
`Room` locks the doors until the boss's `IsDead` is true, so it works with the existing room-clear logic.

## Tuning

- **Too hard to dodge:** lower `beamTrackSpeed` or raise `lockOnTime`.
- **Too many spiders:** lower `maxMinions` or `summonChance`.
- **If you change a clip's timing in Blender,** update the matching fields: `spawnDuration`, `chargeTime`/`fireTime`/`recoverTime`, `hatchOpenTime`, `summonDuration`.
