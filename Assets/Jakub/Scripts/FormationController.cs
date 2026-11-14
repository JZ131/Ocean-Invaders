using UnityEngine;

/// <summary>
/// "Środek" formacji. Porusza się na boki (stała prędkość, odbija się od krańców)
/// i opcjonalnie powoli opada. Ryby (FormationMember) podążają za swoimi slotami względem tego obiektu.
/// Tworzony w runtime przez WaveManager.
/// </summary>
public class FormationController : MonoBehaviour
{
    private Vector2 center;
    private float sideSpeed;     // jednostki Unity / s
    private float sideRange;     // maks. wychylenie od środka w lewo / prawo
    private float descendSpeed;  // jednostki Unity / s w dół

    private float time;

    public void Setup(Vector2 center, float sideSpeed, float sideRange, float descendSpeed)
    {
        this.center = center;
        this.sideSpeed = sideSpeed;
        this.sideRange = sideRange;
        this.descendSpeed = descendSpeed;
        transform.position = center;
    }

    private void Update()
    {
        time += Time.deltaTime;

        float x = center.x;
        if (sideRange > 0.001f && sideSpeed > 0.001f)
            x = center.x - sideRange + Mathf.PingPong(time * sideSpeed, sideRange * 2f);

        float y = center.y - descendSpeed * time;
        transform.position = new Vector3(x, y, 0f);
    }
}