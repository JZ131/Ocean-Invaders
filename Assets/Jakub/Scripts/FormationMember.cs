using UnityEngine;

/// <summary>
/// Ryba w formacji. Najpierw (opcjonalnie) leci trasą wejścia, potem leci do swojego slotu
/// i dalej go śledzi. Dodawany w runtime przez WaveManager.
/// </summary>
public class FormationMember : MonoBehaviour
{
    private FormationController formation;
    private Vector2 slotOffset;
    private float flySpeed;
    private bool entering;

    public void Setup(FormationController formation, Vector2 slotOffset, float flySpeed,
                      WavePath entryPath, float pathSpeed, bool rotate, float rotationOffset)
    {
        this.formation = formation;
        this.slotOffset = slotOffset;
        this.flySpeed = flySpeed;

        if (entryPath != null)
        {
            entering = true;
            var follower = gameObject.AddComponent<PathFollower>();
            follower.Finished += OnPathFinished;
            follower.Begin(entryPath, pathSpeed, rotate, rotationOffset, PathEndAction.Stop);
        }
    }

    private void OnPathFinished(PathFollower follower)
    {
        entering = false;
        Destroy(follower);
    }

    private void Update()
    {
        if (entering || formation == null) return;

        Vector3 target = formation.transform.position + (Vector3)slotOffset;
        target.z = transform.position.z;
        transform.position = Vector3.MoveTowards(transform.position, target, flySpeed * Time.deltaTime);

        // po wejściu trasą (jeśli ryba była obracana) wróć do pozycji bazowej
        transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.identity, 360f * Time.deltaTime);
    }
}