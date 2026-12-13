using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class PlayerWeaponController : MonoBehaviour
{
    [Header("Aktywna broñ")]
    public WeaponData currentWeapon;

    [Header("Lista broni do testów (klawisze 1, 2, 3...)")]
    public WeaponData[] availableWeapons;

    [Header("Punkty wystrza³u")]
    public Transform[] firePoints;

    [Header("Atak specjalny (pickup SpecialAttack)")]
    [Tooltip("Broñ, na któr¹ gracz prze³¹cza siê na czas pickupa.")]
    public WeaponData specialWeapon;

    [Header("Audio (opcjonalne)")]
    public AudioSource audioSource;

    private float nextFireTime;
    private float specialTimer;
    private WeaponData weaponBeforeSpecial;

    public bool IsSpecialActive => specialTimer > 0f;

    private void Start()
    {
        if (currentWeapon == null && availableWeapons != null && availableWeapons.Length > 0)
        {
            currentWeapon = availableWeapons[0];
        }

        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
        }
    }

    private void Update()
    {
        UpdateSpecial();
        HandleWeaponSwitchInput();
        HandleShootingInput();
    }

    private void HandleShootingInput()
    {
        bool isFirePressed = IsFireHeld();

        if (isFirePressed && Time.time >= nextFireTime)
        {
            Shoot();
        }
    }

    private void HandleWeaponSwitchInput()
    {
        if (availableWeapons == null || availableWeapons.Length == 0)
        {
            return;
        }

        for (int i = 0; i < availableWeapons.Length && i < 9; i++)
        {
            if (NumberKeyPressed(i))
            {
                if (IsSpecialActive) weaponBeforeSpecial = availableWeapons[i];   // wróci do niej po specjalu
                else ChangeWeapon(availableWeapons[i]);
            }
        }
    }

    private void Shoot()
    {
        if (currentWeapon == null || currentWeapon.projectilePrefab == null)
        {
            return;
        }

        if (firePoints == null || firePoints.Length == 0)
        {
            Debug.LogWarning("PlayerWeaponController: Nie przypisano ¿adnego FirePoint w Inspektorze!");
            return;
        }

        float safeFireRate = Mathf.Max(0.1f, currentWeapon.fireRate);
        if (OceanRun.Has(UpgradeType.Speed)) safeFireRate *= 1.5f;
        nextFireTime = Time.time + (1f / safeFireRate);

        foreach (Transform firePoint in firePoints)
        {
            if (firePoint == null) continue;
            FireFromPoint(firePoint);
        }

        if (audioSource != null && currentWeapon.shootSound != null)
        {
            audioSource.PlayOneShot(currentWeapon.shootSound);
        }
    }

    private void FireFromPoint(Transform firePoint)
    {
        int count = OceanRun.Has(UpgradeType.Triple) ? 3 : Mathf.Max(1, currentWeapon.projectileCount);
        int damage = currentWeapon.damage + (OceanRun.Has(UpgradeType.Damage) ? 1 : 0);

        for (int i = 0; i < count; i++)
        {
            float angleOffset = 0f;

            if (count > 1)
            {
                float startAngle = -currentWeapon.spreadAngle / 2f;
                float step = currentWeapon.spreadAngle / (count - 1);
                angleOffset = startAngle + step * i;
            }

            Quaternion spawnRotation = firePoint.rotation * Quaternion.Euler(0f, 0f, angleOffset);

            // Miejsce na podmianê na Object Pool w póŸniejszym sprincie
            GameObject projectile = Instantiate(
                currentWeapon.projectilePrefab,
                firePoint.position,
                spawnRotation
            );

            projectile.GetComponent<PlayerProjectile>()?.Initialize(damage, currentWeapon.projectileSpeed);
        }
    }

    public void ChangeWeapon(WeaponData newWeapon)
    {
        if (newWeapon == null) return;

        currentWeapon = newWeapon;
        Debug.Log($"Zmieniono broñ na: {currentWeapon.weaponName}");
    }

    /// <summary>W³¹cza broñ specjaln¹ na podany czas. Kolejny pickup przed³u¿a czas.</summary>
    public void ActivateSpecial(float duration)
    {
        if (specialWeapon == null)
        {
            Debug.LogWarning("PlayerWeaponController: nie przypisano Special Weapon - atak specjalny pominiêty.");
            return;
        }

        if (!IsSpecialActive) weaponBeforeSpecial = currentWeapon;   // zapamiêtaj tylko przy pierwszym
        ChangeWeapon(specialWeapon);
        specialTimer = Mathf.Max(specialTimer, duration);
    }

    /// <summary>Koñczy atak specjalny od razu i wraca do poprzedniej broni.</summary>
    public void CancelSpecial()
    {
        if (!IsSpecialActive) return;
        specialTimer = 0f;
        if (weaponBeforeSpecial != null) ChangeWeapon(weaponBeforeSpecial);
    }

    private void UpdateSpecial()
    {
        if (!IsSpecialActive) return;
        specialTimer -= Time.deltaTime;
        if (specialTimer <= 0f)
        {
            specialTimer = 0f;
            if (weaponBeforeSpecial != null) ChangeWeapon(weaponBeforeSpecial);
        }
    }

    // Strza³ (spacja / lewy przycisk myszy) - dzia³a z nowym Input Systemem i ze starym Input Managerem
    private bool IsFireHeld()
    {
#if ENABLE_INPUT_SYSTEM
        bool key = Keyboard.current != null && Keyboard.current.spaceKey.isPressed;
        bool mouse = Mouse.current != null && Mouse.current.leftButton.isPressed;
        return key || mouse;
#else
        return Input.GetKey(KeyCode.Space) || Input.GetMouseButton(0);
#endif
    }

    // Klawisze 1-9 do zmiany broni (index 0 = klawisz 1)
    private bool NumberKeyPressed(int index)
    {
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current == null) return false;
        Key key = Key.Digit1 + index;
        return Keyboard.current[key].wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Alpha1 + index);
#endif
    }
}