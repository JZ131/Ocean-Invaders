using UnityEngine;

/// <summary>
/// Pocisk gracza. Leci w kierunku swojej osi Y (w górę, jeśli FirePoint nie jest obrócony),
/// zadaje obrażenia rybom i (opcjonalnie) przebija bańki wrogów.
/// Dane (obrażenia, prędkość) ustawia PlayerWeaponController z WeaponData.
/// </summary>
[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public class PlayerProjectile : MonoBehaviour
{
    [SerializeField] private float lifetime = 3f;          // potem znika (poza ekranem)
    [SerializeField] private bool popsEnemyBubbles = true;  // przebija pociski ryb

    [Header("Domyślne (gdy nikt nie wywoła Initialize)")]
    [SerializeField] private int defaultDamage = 1;
    [SerializeField] private float defaultSpeed = 12f;

    private Rigidbody2D rb;
    private int damage;
    private bool hit;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        // Dynamic bez grawitacji: wykrywa triggery ryb (Kinematic)
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;   // szybki pocisk nie przeleci przez rybę
        GetComponent<Collider2D>().isTrigger = true;

        damage = defaultDamage;
        rb.linearVelocity = transform.up * defaultSpeed;
    }

    /// <summary>Wywoływane przez PlayerWeaponController zaraz po Instantiate.</summary>
    public void Initialize(int damage, float speed)
    {
        this.damage = damage;
        rb.linearVelocity = transform.up * speed;
    }

    private void Start()
    {
        Destroy(gameObject, lifetime);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (hit) return;

        Enemy enemy = other.GetComponentInParent<Enemy>();
        if (enemy != null)
        {
            hit = true;
            enemy.TakeDamage(damage);
            Destroy(gameObject);
            return;
        }

        if (popsEnemyBubbles)
        {
            EnemyProjectile bubble = other.GetComponentInParent<EnemyProjectile>();
            if (bubble != null)
            {
                hit = true;
                bubble.Pop();
                Destroy(gameObject);
            }
        }
    }
}
