using UnityEngine;

public class PlayerWeaponController : MonoBehaviour
{
    [Header("Aktywna broñ")]
    public WeaponData currentWeapon;

    [Header("Lista broni do testów (klawisze 1, 2, 3...)")]
    public WeaponData[] availableWeapons;

    [Header("Punkty wystrza³u")]
    public Transform[] firePoints;

    [Header("Audio (opcjonalne)")]
    public AudioSource audioSource;

    private float nextFireTime;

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
        HandleWeaponSwitchInput();
        HandleShootingInput();
    }

    private void HandleShootingInput()
    {
        bool isFirePressed = Input.GetKey(KeyCode.Space) || Input.GetMouseButton(0);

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
            if (Input.GetKeyDown(KeyCode.Alpha1 + i))
            {
                ChangeWeapon(availableWeapons[i]);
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
        int count = Mathf.Max(1, currentWeapon.projectileCount);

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

            // Po dodaniu skryptu pocisku odkomentuj poni¿sz¹ liniê:
            // projectile.GetComponent<Projectile>()?.Initialize(currentWeapon.damage, currentWeapon.projectileSpeed);
        }
    }

    public void ChangeWeapon(WeaponData newWeapon)
    {
        if (newWeapon == null) return;

        currentWeapon = newWeapon;
        Debug.Log($"Zmieniono broñ na: {currentWeapon.weaponName}");
    }
}