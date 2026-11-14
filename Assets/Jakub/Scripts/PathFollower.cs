using System;
using UnityEngine;

/// <summary>Co ryba robi po dojściu do końca (otwartej) ścieżki.</summary>
public enum PathEndAction
{
    Stop,    // zatrzymuje się w ostatnim punkcie i czeka, aż ją zestrzelisz
    Escape   // znika (uciekła z planszy, bez dropu) - fala może się wtedy skończyć bez zabicia jej
}

/// <summary>
/// Prowadzi obiekt wzdłuż WavePath. Dodawany w runtime przez WaveManager / FormationMember,
/// więc nie trzeba go dokładać do prefabów. Kierunek patrzenia ryby ustawia FishFacing.
/// </summary>
public class PathFollower : MonoBehaviour
{
    /// <summary>Wywoływane po dojściu do końca trasy przy PathEndAction.Stop.</summary>
    public event Action<PathFollower> Finished;

    private WavePath path;
    private float speed;
    private float distance;
    private PathEndAction endAction;

    public void Begin(WavePath path, float speed, PathEndAction endAction)
    {
        this.path = path;
        this.speed = speed;
        this.endAction = endAction;
        distance = 0f;
    }

    private void Update()
    {
        if (path == null) return;

        distance += speed * Time.deltaTime;

        Vector3 target = path.GetPoint(distance);
        target.z = transform.position.z;
        transform.position = target;

        // zapętlona trasa nie ma końca - ryba krąży, aż zginie
        if (path.ClosedLoop || distance < path.Length) return;

        if (endAction == PathEndAction.Escape)
        {
            Destroy(gameObject);
        }
        else
        {
            path = null;   // zostaje w ostatnim punkcie
            Finished?.Invoke(this);
        }
    }
}