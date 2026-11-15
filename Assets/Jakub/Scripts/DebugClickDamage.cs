using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// TYLKO DO TESTÓW, dopóki nie ma gracza:
/// - kliknięcie w pickup zbiera go (punkty trafiają do PointsManager),
/// - kliknięcie w rybę zadaje jej obrażenia.
/// Wrzuć na jeden pusty obiekt na scenie. Usuń, gdy gracz będzie strzelał i zbierał pickupy sam.
/// </summary>
public class DebugClickDamage : MonoBehaviour, IPickupCollector
{
    [SerializeField, Min(1)] private int damage = 1;
    [SerializeField] private Camera cam;   // jeśli puste, użyje Camera.main (kamera z tagiem MainCamera)

    private readonly List<Collider2D> hits = new List<Collider2D>();
    private ContactFilter2D filter;

    private void Awake()
    {
        if (cam == null) cam = Camera.main;
        filter = new ContactFilter2D().NoFilter();   // NoFilter = łapie też triggery (nasze collidery to triggery)
    }

    private void Update()
    {
        if (!ClickedThisFrame(out Vector2 screenPos)) return;
        if (cam == null) return;

        Vector2 worldPos = cam.ScreenToWorldPoint(screenPos);
        hits.Clear();
        Physics2D.OverlapPoint(worldPos, filter, hits);
        if (hits.Count == 0) return;

        // pickup ma pierwszeństwo - często spada tuż przed rybą
        foreach (var hit in hits)
        {
            Pickup pickup = hit.GetComponentInParent<Pickup>();
            if (pickup != null) { pickup.CollectBy(this); return; }
        }

        // GetComponentInParent: działa też, gdy collider jest na dziecku, a Enemy na obiekcie głównym
        foreach (var hit in hits)
        {
            IDamageable target = hit.GetComponentInParent<IDamageable>();
            if (target != null) { target.TakeDamage(damage); return; }
        }
    }

    // Tak samo powinien wyglądać Collect() w skrypcie gracza.
    public void Collect(PickupData pickup)
    {
        switch (pickup.type)
        {
            case PickupType.Points:
                PointsManager.Instance.AddPoints(pickup.value);
                break;
            default:
                Debug.Log($"[Debug] Zebrano {pickup.type} ({pickup.duration} s) - obsłuży to skrypt gracza.");
                break;
        }
    }

    private bool ClickedThisFrame(out Vector2 screenPos)
    {
#if ENABLE_INPUT_SYSTEM
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            screenPos = Mouse.current.position.ReadValue();
            return true;
        }
#elif ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetMouseButtonDown(0))
        {
            screenPos = Input.mousePosition;
            return true;
        }
#endif
        screenPos = default;
        return false;
    }
}