using UnityEngine;

public class EnemyHealth : MonoBehaviour
{
    [SerializeField]int startinghealth=3;
    int currentHealth;

    [Header("Loot")]
    [SerializeField] GameObject dropPrefab;
    [SerializeField, Range(0f, 1f)] float dropChance = 0.25f;

    [Header("Sounds")]
    [SerializeField] AudioClip[] hitSounds;
    [SerializeField] AudioClip[] deathSounds;
    [SerializeField, Range(0f, 1f)] float soundVolume = 0.8f;

    // Raised for every hit on any enemy; true when the hit killed it (drives the HUD hit marker)
    public static event System.Action<bool> Hit;
    // Raised on this enemy only, every time it takes damage (drives the boss health bar)
    public event System.Action<EnemyHealth> Damaged;

    public int CurrentHealth => currentHealth;
    public int MaxHealth => startinghealth;

    private void Awake()
    {
        currentHealth = startinghealth;
    }

    public void TakeDamage(int damage)
    {
        if (currentHealth <= 0) return;

        currentHealth -= damage;
        Hit?.Invoke(currentHealth <= 0);
        Damaged?.Invoke(this);
        SoundFX.Play(currentHealth <= 0 ? deathSounds : hitSounds, transform.position + Vector3.up, soundVolume);
        CheckDeath();
    }

    private void CheckDeath()
    {
        if (currentHealth <= 0)
        {
            Enemy enemy = GetComponent<Enemy>();
            if (enemy) enemy.Die();
            else Destroy(gameObject);

            TrySpawnDrop();
        }
    }

    void TrySpawnDrop()
    {
        if (!dropPrefab || Random.value >= dropChance) return;

        Vector3 spawnPos = transform.position;
        if(Physics.Raycast(transform.position + Vector3.up, Vector3.down, out RaycastHit hit, 50f,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            spawnPos = hit.point;
        }

        Instantiate(dropPrefab, spawnPos, Quaternion.identity);
    }
}
