using UnityEngine;

/// <summary>
/// Ryba pływająca losowo po wyznaczonym obszarze ekranu (tryb Random w WaveManager).
/// Wpływa z góry, potem płynie do losowych punktów z krótkimi przerwami.
/// Dodawany w runtime przez WaveManager - nie trzeba go dokładać do prefabów.
/// </summary>
public class RandomSwimmer : MonoBehaviour
{
    private Rect area;
    private float speed;
    private float pauseMin, pauseMax;

    private Vector2 target;
    private float pauseTimer;

    private bool diving;
    private float diveSpeed;
    private float despawnY;

    /// <param name="area">Obszar pływania w jednostkach świata.</param>
    /// <param name="speed">Prędkość pływania (jednostki/s).</param>
    public void Setup(Rect area, float speed, float pauseMin, float pauseMax)
    {
        this.area = area;
        this.speed = speed * Random.Range(0.85f, 1.15f);   // każda ryba trochę inna
        this.pauseMin = Mathf.Max(0f, pauseMin);
        this.pauseMax = Mathf.Max(this.pauseMin, pauseMax);

        // pierwszy cel: wpłynięcie na ekran mniej więcej pod miejscem spawnu
        target = new Vector2(
            Mathf.Clamp(transform.position.x, area.xMin, area.xMax),
            Random.Range(area.yMin, area.yMax));
    }

    /// <summary>Szybki odpływ w dół. Ryba znika pod ekranem bez dropu.</summary>
    public void Dive(float speed, float despawnBelowY)
    {
        diving = true;
        diveSpeed = speed;
        despawnY = despawnBelowY;
    }

    /// <summary>Ryba znika od razu, bez dropu.</summary>
    public void Vanish() => Destroy(gameObject);

    private void Update()
    {
        float dt = Time.deltaTime;

        if (diving)
        {
            transform.position += Vector3.down * diveSpeed * dt;
            if (transform.position.y < despawnY) Destroy(gameObject);
            return;
        }

        if (pauseTimer > 0f)
        {
            pauseTimer -= dt;
            return;
        }

        Vector3 pos = transform.position;
        Vector2 next = Vector2.MoveTowards(pos, target, speed * dt);
        transform.position = new Vector3(next.x, next.y, pos.z);

        if ((next - target).sqrMagnitude < 0.0025f)
        {
            pauseTimer = Random.Range(pauseMin, pauseMax);
            target = new Vector2(Random.Range(area.xMin, area.xMax), Random.Range(area.yMin, area.yMax));
        }
    }
}
