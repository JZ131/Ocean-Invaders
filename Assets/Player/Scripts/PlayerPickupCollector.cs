using UnityEngine;

/// <summary>
/// Zbieranie pickupów przez łódź. Rozdziela je do odpowiednich skryptów:
/// punkty -> PointsManager, tarcza -> PlayerHealth, atak specjalny -> PlayerWeaponController.
/// Musi być na tym samym obiekcie co collider gracza (tam szukają go pickupy).
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class PlayerPickupCollector : MonoBehaviour, IPickupCollector
{
    [SerializeField] private PlayerHealth health;             // puste = szuka na tym obiekcie
    [SerializeField] private PlayerWeaponController weapon;   // puste = szuka na tym obiekcie

    private void Awake()
    {
        if (health == null) health = GetComponent<PlayerHealth>();
        if (weapon == null) weapon = GetComponent<PlayerWeaponController>();
    }

    public void Collect(PickupData pickup)
    {
        switch (pickup.type)
        {
            case PickupType.Points:
                PointsManager.Instance.AddPoints(pickup.value);
                break;

            case PickupType.Shield:
                if (health != null) health.ActivateShield(pickup.duration);
                else Debug.LogWarning("PlayerPickupCollector: brak PlayerHealth - tarcza pominięta.");
                break;

            case PickupType.SpecialAttack:
                if (weapon != null) weapon.ActivateSpecial(pickup.duration);
                else Debug.LogWarning("PlayerPickupCollector: brak PlayerWeaponController - atak specjalny pominięty.");
                break;
        }
    }
}
