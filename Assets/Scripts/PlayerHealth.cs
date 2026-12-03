using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class PlayerHealth : MonoBehaviour
{
    [SerializeField] int startingHealth = 10;
    [SerializeField] Image healthBarFill;
    [SerializeField] AudioClip[] hurtSounds;

    int currentHealth;

    public int CurrentHealth => currentHealth;
    public int MaxHealth => startingHealth;
    // World position the damage came from (the player's own position if unknown)
    public event System.Action<Vector3> Damaged;

    private void Awake()
    {
        currentHealth = startingHealth;
        UpdateHealthBar();
    }
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
    
    public void TakeDamage(int damage) => TakeDamage(damage, transform.position);

    public void TakeDamage(int damage, Vector3 source)
    {
        currentHealth -= damage;
        UpdateHealthBar();
        SoundFX.Play(hurtSounds, 0.8f);
        Damaged?.Invoke(source);
        if (currentHealth <= 0)
        {
            Die();
        }
    }

    void UpdateHealthBar()
    {
        healthBarFill.fillAmount = (float)currentHealth / startingHealth;
    }

    bool dead;

    void Die()
    {
        if (dead) return;   // several hits can land in the same frame
        dead = true;
        SaveSystem.Data.deaths++;
        SaveSystem.Save();
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
