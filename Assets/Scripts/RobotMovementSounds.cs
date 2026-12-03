using UnityEngine;
using UnityEngine.AI;

// Robotic movement sounds. Walkers (the player, RobotGunner, Spider) play a step every few metres
// travelled: a footfall, a metal clank and a servo whirr layered together, with the occasional
// hydraulic hiss. Hovering robots use the looping hum instead. Goes quiet when the enemy dies.
// Alternatively a recorded walking loop (walkLoop) plays while moving on the ground, in place of single steps.
public class RobotMovementSounds : MonoBehaviour
{
    [Header("Steps")]
    [SerializeField] AudioClip[] footfallSounds;
    [SerializeField] AudioClip[] clankSounds;
    [SerializeField] AudioClip[] servoSounds;
    [SerializeField] AudioClip[] hissSounds;
    [Tooltip("Metres travelled between steps.")]
    [SerializeField] float stepDistance = 1.4f;
    [SerializeField, Range(0f, 1f)] float volume = 0.6f;
    [SerializeField, Range(0f, 1f)] float servoVolume = 0.3f;
    [Tooltip("Below 1 = heavier, above 1 = smaller and lighter.")]
    [SerializeField] float pitch = 1f;
    [SerializeField, Range(0f, 1f)] float hissChance = 0.15f;
    [Tooltip("For the player: plays in 2D instead of from the body's position.")]
    [SerializeField] bool flat2D;
    [SerializeField] float hearingDistance = 30f;

    [Header("Walking loop (optional)")]
    [Tooltip("A recorded walking loop played while moving on the ground, faded in and out with movement.")]
    [SerializeField] AudioClip walkLoop;
    [Tooltip("Speed (m/s) that plays the loop at normal pitch; sprinting plays it slightly faster.")]
    [SerializeField] float walkLoopSpeed = 6f;

    [Header("Hover (optional)")]
    [Tooltip("Looping AudioSource for robots that float instead of walking.")]
    [SerializeField] AudioSource hoverLoop;

    Enemy enemy;
    NavMeshAgent agent;
    CharacterController controller;
    Vector3 lastPosition;
    float travelled;
    float hoverVolume;
    AudioSource walkSource;
    float smoothedSpeed;
    float airTime;

    private void Awake()
    {
        enemy = GetComponent<Enemy>();
        agent = GetComponent<NavMeshAgent>();
        controller = GetComponent<CharacterController>();
        if (hoverLoop) hoverVolume = hoverLoop.volume;
        if (walkLoop)
        {
            walkSource = gameObject.AddComponent<AudioSource>();
            walkSource.clip = walkLoop;
            walkSource.loop = true;
            walkSource.playOnAwake = false;
            walkSource.volume = 0f;
            walkSource.spatialBlend = flat2D ? 0f : 1f;
            walkSource.rolloffMode = AudioRolloffMode.Logarithmic;
            walkSource.minDistance = 2.5f;
            walkSource.maxDistance = hearingDistance;
            walkSource.dopplerLevel = 0f;
        }
    }

    private void OnEnable()
    {
        lastPosition = transform.position;
        if (walkSource && !walkSource.isPlaying)
        {
            walkSource.Play();
            walkSource.time = Random.Range(0f, walkLoop.length * 0.9f);   // don't always start at the same step
        }
    }

    private void Update()
    {
        if (enemy && enemy.IsDead)
        {
            if (hoverLoop) hoverLoop.volume = Mathf.MoveTowards(hoverLoop.volume, 0f, hoverVolume * Time.deltaTime * 2f);
            if (walkSource) walkSource.volume = Mathf.MoveTowards(walkSource.volume, 0f, Time.deltaTime * 2f);
            return;
        }
        if (Time.deltaTime <= 0f) return;   // paused

        Vector3 position = transform.position;
        Vector3 moved = position - lastPosition;
        moved.y = 0f;
        lastPosition = position;

        float distance = moved.magnitude;
        float speed = distance / Time.deltaTime;
        bool teleported = speed > 15f;
        bool grounded = OnGround();
        airTime = grounded ? 0f : airTime + Time.deltaTime;
        if (walkSource) UpdateWalkLoop(teleported ? 0f : speed, airTime < 0.15f);

        if (footfallSounds.Length == 0 && clankSounds.Length == 0) return;
        // Ignore teleports and anything that isn't walking on the ground (spider leaps, drops, jumps)
        if (teleported || !grounded) return;

        travelled += distance;
        if (travelled < stepDistance) return;
        travelled = 0f;
        Step();
    }

    void UpdateWalkLoop(float speed, bool grounded)
    {
        smoothedSpeed = Mathf.Lerp(smoothedSpeed, speed, 1f - Mathf.Exp(-10f * Time.deltaTime));
        bool walking = grounded && smoothedSpeed > 0.8f;
        float target = walking ? volume : 0f;
        walkSource.volume = Mathf.MoveTowards(walkSource.volume, target, Time.deltaTime * (walking ? 6f : 4f));
        if (walking) walkSource.pitch = pitch * Mathf.Clamp(smoothedSpeed / walkLoopSpeed, 0.9f, 1.15f);
    }

    bool OnGround()
    {
        if (controller) return controller.isGrounded;
        if (agent) return agent.enabled;
        return true;
    }

    void Step()
    {
        Vector3? at = flat2D ? null : transform.position;
        Play(footfallSounds, at, volume);
        Play(clankSounds, at, volume * 0.7f);
        Play(servoSounds, at, servoVolume);
        if (Random.value < hissChance) Play(hissSounds, at, servoVolume * 0.8f);
    }

    void Play(AudioClip[] clips, Vector3? at, float vol)
    {
        SoundFX.Play(SoundFX.Pick(clips), at, vol, 0.08f, hearingDistance, pitch);
    }
}
