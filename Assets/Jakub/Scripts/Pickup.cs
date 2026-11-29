using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class Pickup : MonoBehaviour
{
    [SerializeField] private PickupData data;            // dane pickupa (typ, wartość, czas efektu)
    [SerializeField] private float destroyBelowY = -8f;  // dopasujcie do wysokości planszy

    public PickupData Data => data;

    private bool collected;

    private void Update()
    {
        float speed = data != null ? data.fallSpeed : 2f;
        transform.Translate(Vector3.down * speed * Time.deltaTime, Space.World);

        if (transform.position.y < destroyBelowY) Destroy(gameObject);
    }

    /// <summary>Zbiera pickup (gracz przez zderzenie albo testowe kliknięcie).</summary>
    public void CollectBy(IPickupCollector collector)
    {
        if (collected || data == null || collector == null) return;
        collected = true;   // nie da się zebrać dwa razy w tej samej klatce

        collector.Collect(data);
        AudioManager.PlaySfx(data.collectSound, data.collectVolume);
        Destroy(gameObject);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.TryGetComponent(out IPickupCollector collector))
            CollectBy(collector);
    }
}