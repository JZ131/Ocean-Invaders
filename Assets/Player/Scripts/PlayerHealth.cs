using System;
using UnityEngine;

/// <summary>
/// Życie łodzi i tarcza. Musi być na tym samym obiekcie co collider gracza
/// (obiekt z tagiem "Player"), bo ryby i ich pociski szukają go właśnie tam.
/// Pickupy zbiera PlayerPickupCollector.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class PlayerHealth : MonoBehaviour, IDamageable
{
    [Header("Życie")]
    [SerializeField, Min(1)] private int maxHealth = 3;
    [Tooltip("Ile sekund po trafieniu łódź jest nietykalna (miga).")]
    [SerializeField] private float invulnerabilityTime = 1.5f;
    [SerializeField] private float blinkInterval = 0.1f;
    [SerializeField] private SpriteRenderer spriteRenderer;   // puste = pierwszy w dzieciach

    [Header("Tarcza")]
    [Tooltip("Opcjonalna grafika tarczy (np. dziecko z bańką wokół łodzi) - włączana, gdy tarcza działa.")]
    [SerializeField] private GameObject shieldVisual;

    [Header("Dźwięki")]
    [SerializeField] private AudioClip hitSound;
    [SerializeField] private AudioClip deathSound;
    [SerializeField, Range(0f, 1f)] private float soundVolume = 1f;

    /// <summary>(aktualne życie, maksymalne życie) - np. do serduszek w UI.</summary>
    public event Action<int, int> HealthChanged;
    public event Action Died;

    public int CurrentHealth { get; private set; }
    public int MaxHealth => maxHealth;
    public bool IsShielded => shieldTimer > 0f;
    public bool IsDead => CurrentHealth <= 0;

    private float invulnerableTimer;
    private float shieldTimer;

    private void Awake()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (!CompareTag("Player"))
            Debug.LogWarning("PlayerHealth: obiekt gracza nie ma tagu 'Player' - pociski ryb nie będą go trafiać.");

        if (OceanRun.Has(UpgradeType.Life)) maxHealth++;
        CurrentHealth = maxHealth;
        if (shieldVisual != null) shieldVisual.SetActive(false);
    }

    private void Start() => HealthChanged?.Invoke(CurrentHealth, maxHealth);

    // ---------- obrażenia ----------

    public void TakeDamage(int amount)
    {
        if (IsDead || IsShielded || invulnerableTimer > 0f || amount <= 0) return;

        CurrentHealth = Mathf.Max(0, CurrentHealth - amount);
        HealthChanged?.Invoke(CurrentHealth, maxHealth);

        if (CurrentHealth == 0) { Die(); return; }

        AudioManager.PlaySfx(hitSound, soundVolume);
        invulnerableTimer = invulnerabilityTime;
    }

    public void Heal(int amount)
    {
        if (IsDead || amount <= 0) return;
        CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + amount);
        HealthChanged?.Invoke(CurrentHealth, maxHealth);
    }

    /// <summary>Np. dla ulepszenia "więcej życia".</summary>
    public void IncreaseMaxHealth(int amount, bool healToo = true)
    {
        maxHealth += Mathf.Max(0, amount);
        if (healToo) CurrentHealth += Mathf.Max(0, amount);
        HealthChanged?.Invoke(CurrentHealth, maxHealth);
    }

    private void Die()
    {
        AudioManager.PlaySfx(deathSound, soundVolume);
        Died?.Invoke();
        gameObject.SetActive(false);   // ekran przegranej podepnijcie pod zdarzenie Died
    }

    // ---------- tarcza ----------

    /// <summary>Włącza tarczę na podany czas. Kolejna tarcza przedłuża czas.</summary>
    public void ActivateShield(float duration)
    {
        shieldTimer = Mathf.Max(shieldTimer, duration);
    }

    // ---------- timery i miganie ----------

    private void Update()
    {
        float dt = Time.deltaTime;

        if (shieldTimer > 0f) shieldTimer -= dt;
        if (shieldVisual != null && shieldVisual.activeSelf != IsShielded) shieldVisual.SetActive(IsShielded);

        if (invulnerableTimer > 0f)
        {
            invulnerableTimer -= dt;
            if (spriteRenderer != null)
                spriteRenderer.enabled = invulnerableTimer <= 0f || Mathf.Repeat(invulnerableTimer, blinkInterval * 2f) > blinkInterval;
        }
    }
}
