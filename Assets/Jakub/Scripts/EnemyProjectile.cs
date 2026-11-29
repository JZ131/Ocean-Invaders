using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class EnemyProjectile : MonoBehaviour
{
    [SerializeField] private float lifetime = 6f;   // zabezpieczenie, gdyby pocisk nigdzie nie trafił

    [Header("Dźwięk")]
    [SerializeField] private AudioClip popSound;    // pękająca bańka
    [SerializeField, Range(0f, 1f)] private float popVolume = 0.8f;
    [Tooltip("Pękaj z dźwiękiem także po upływie Lifetime (zwykle bańka jest już wtedy poza ekranem).")]
    [SerializeField] private bool popOnLifetimeEnd = false;

    private int damage;
    private float speed;
    private Vector2 direction = Vector2.down;
    private float age;
    private bool popped;

    /// <summary>Wywoływane przez EnemyShooter zaraz po Instantiate.</summary>
    public void Init(int damage, float speed, Vector2? dir = null)
    {
        this.damage = damage;
        this.speed = speed;
        if (dir.HasValue) direction = dir.Value.normalized;
    }

    /// <summary>Bańka pęka: dźwięk + zniszczenie. Mogą to wywołać np. pociski gracza.</summary>
    public void Pop(bool playSound = true)
    {
        if (popped) return;
        popped = true;

        if (playSound) AudioManager.PlaySfx(popSound, popVolume);
        Destroy(gameObject);
    }

    private void Update()
    {
        transform.Translate(direction * speed * Time.deltaTime, Space.World);

        age += Time.deltaTime;
        if (age >= lifetime) Pop(popOnLifetimeEnd);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        // Trafia tylko w gracza - ignoruje wrogów i pickupy.
        if (!other.CompareTag("Player")) return;

        if (other.TryGetComponent(out IDamageable target))
            target.TakeDamage(damage);

        Pop();
    }
}