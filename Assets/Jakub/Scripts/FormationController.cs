using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// "Środek" grupy ryb (formacji albo grupy ze ścieżki). Stoi w miejscu, dopóki WaveManager
/// nie wywoła StartMoving - potem jeździ na boki między granicami i opcjonalnie opada.
/// Ryby (FormationMember) trzymają się swoich slotów względem tego obiektu.
/// Tworzony w runtime przez WaveManager.
/// </summary>
public class FormationController : MonoBehaviour
{
    private float sideSpeed;     // jednostki Unity / s
    private float descendSpeed;  // jednostki Unity / s w dół

    private bool moving;
    private float leftX, rightX; // granice ruchu ŚRODKA grupy
    private float dir = 1f;

    private readonly List<FormationMember> members = new List<FormationMember>();

    /// <summary>Żywe ryby w grupie, w kolejności dodania.</summary>
    public IReadOnlyList<FormationMember> Members
    {
        get { members.RemoveAll(m => m == null); return members; }
    }

    public void Setup(Vector2 center, float sideSpeed, float descendSpeed)
    {
        this.sideSpeed = sideSpeed;
        this.descendSpeed = descendSpeed;
        transform.position = center;
    }

    public void Register(FormationMember member) => members.Add(member);

    /// <summary>Czy wszystkie żywe ryby doleciały na swoje miejsca.</summary>
    public bool AllInSlots()
    {
        foreach (var m in Members)
            if (!m.InSlot) return false;
        return true;
    }

    /// <summary>Najbardziej wysunięte w lewo / prawo sloty (względem środka grupy).</summary>
    public void GetSlotExtents(out float minX, out float maxX)
    {
        minX = 0f; maxX = 0f;
        bool first = true;
        foreach (var m in Members)
        {
            float x = m.SlotOffset.x;
            if (first) { minX = maxX = x; first = false; }
            else { minX = Mathf.Min(minX, x); maxX = Mathf.Max(maxX, x); }
        }
    }

    /// <summary>Start ruchu: środek grupy odbija się między leftX a rightX.</summary>
    public void StartMoving(float leftX, float rightX)
    {
        this.leftX = Mathf.Min(leftX, rightX);
        this.rightX = Mathf.Max(leftX, rightX);
        moving = true;
    }

    private void Update()
    {
        if (!moving) return;

        Vector3 p = transform.position;

        if (sideSpeed > 0.001f && rightX - leftX > 0.001f)
        {
            p.x += dir * sideSpeed * Time.deltaTime;
            if (p.x >= rightX && dir > 0f) dir = -1f;
            else if (p.x <= leftX && dir < 0f) dir = 1f;
        }

        p.y -= descendSpeed * Time.deltaTime;
        transform.position = p;
    }
}