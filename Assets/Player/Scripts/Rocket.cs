using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Rakieta gracza. Leci w kierunku swojej osi Y, przy trafieniu w rybę wybucha
/// i rani wszystkie ryby w promieniu. Bańki ryb przelatuje bez zatrzymania.
/// Parametry ustawia PlayerRocketLauncher.
/// </summary>
[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public class Rocket : MonoBehaviour
{
    [SerializeField] private float lifetime = 4f;
    [Tooltip("Wybuchnij także po upływie Lifetime (zwykle rakieta jest już poza ekranem).")]
    [SerializeField] private bool explodeOnLifetimeEnd = false;

    [Header("Wybuch")]
    [Tooltip("Opcjonalny efekt (np. prefab z animacją lub Particle System) - usuń go sam po zakończeniu.")]
    [SerializeField] private GameObject explosionEffect;
    [SerializeField] private AudioClip explosionSound;
    [SerializeField, Range(0f, 1f)] private float explosionVolume = 1f;

    private Rigidbody2D rb;
    private int damage = 3;
    private float radius = 1.5f;
    private float age;
    private bool exploded;

    private readonly List<Collider2D> hits = new List<Collider2D>();
    private readonly HashSet<Enemy> damaged = new HashSet<Enemy>();

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        // Dynamic bez grawitacji: wykrywa triggery ryb (Kinematic)
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        GetComponent<Collider2D>().isTrigger = true;
    }

    public void Initialize(int damage, float speed, float radius)
    {
        this.damage = damage;
        this.radius = radius;
        rb.linearVelocity = transform.up * speed;
    }

    private void Update()
    {
        age += Time.deltaTime;
        if (age < lifetime) return;

        if (explodeOnLifetimeEnd) Explode();
        else Destroy(gameObject);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponentInParent<Enemy>() != null) Explode();
    }

    private void Explode()
    {
        if (exploded) return;
        exploded = true;

        // każda ryba w promieniu dostaje obrażenia raz (nawet jeśli ma kilka colliderów)
        hits.Clear();
        damaged.Clear();
        var filter = new ContactFilter2D().NoFilter();   // łapie też triggery
        Physics2D.OverlapCircle(transform.position, radius, filter, hits);

        foreach (var col in hits)
        {
            Enemy enemy = col.GetComponentInParent<Enemy>();
            if (enemy != null && damaged.Add(enemy)) enemy.TakeDamage(damage);
        }

        if (explosionEffect != null) Instantiate(explosionEffect, transform.position, Quaternion.identity);
        AudioManager.PlaySfx(explosionSound, explosionVolume);
        Destroy(gameObject);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.5f, 0f, 0.5f);
        Gizmos.DrawWireSphere(transform.position, radius);
    }
}
