using UnityEngine;

/// <summary>
/// Ryba w formacji. Najpierw (opcjonalnie) leci trasą wejścia, potem leci do swojego slotu
/// i dalej go śledzi. Na koniec fali może zanurkować w dół albo zniknąć.
/// Dodawany w runtime przez WaveManager.
/// </summary>
public class FormationMember : MonoBehaviour
{
    private FormationController formation;
    private Vector2 slotOffset;
    private float flySpeed;

    private PathFollower follower;   // aktywny tylko podczas wejścia po trasie

    private bool diving;
    private float diveSpeed;
    private float despawnY;

    public Vector2 SlotOffset => slotOffset;

    /// <summary>Czy ryba skończyła wejście i siedzi na swoim miejscu w grupie.</summary>
    public bool InSlot
    {
        get
        {
            if (follower != null || diving || formation == null) return false;
            Vector2 target = (Vector2)formation.transform.position + slotOffset;
            return Vector2.Distance(transform.position, target) < 0.05f;
        }
    }

    public void Setup(FormationController formation, Vector2 slotOffset, float flySpeed,
                      WavePath entryPath, float pathSpeed)
    {
        this.formation = formation;
        this.slotOffset = slotOffset;
        this.flySpeed = flySpeed;

        if (formation != null) formation.Register(this);

        if (entryPath != null)
        {
            follower = gameObject.AddComponent<PathFollower>();
            follower.Finished += OnPathFinished;
            follower.Begin(entryPath, pathSpeed, PathEndAction.Stop);
        }
    }

    /// <summary>Szybki odpływ w dół. Ryba znika pod ekranem bez dropu.</summary>
    public void Dive(float speed, float despawnBelowY)
    {
        StopEntry();
        diving = true;
        diveSpeed = speed;
        despawnY = despawnBelowY;
    }

    /// <summary>Ryba znika od razu, bez dropu.</summary>
    public void Vanish()
    {
        Destroy(gameObject);
    }

    private void OnPathFinished(PathFollower f) => StopEntry();

    private void StopEntry()
    {
        if (follower == null) return;
        follower.Finished -= OnPathFinished;
        Destroy(follower);
        follower = null;
    }

    private void Update()
    {
        if (diving)
        {
            transform.position += Vector3.down * diveSpeed * Time.deltaTime;
            if (transform.position.y < despawnY) Destroy(gameObject);
            return;
        }

        if (follower != null || formation == null) return;   // jeszcze leci trasą wejścia

        Vector3 target = formation.transform.position + (Vector3)slotOffset;
        target.z = transform.position.z;
        transform.position = Vector3.MoveTowards(transform.position, target, flySpeed * Time.deltaTime);
    }
}