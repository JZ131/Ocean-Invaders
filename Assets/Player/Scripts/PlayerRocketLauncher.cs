using System;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Rakieta pod prawym przyciskiem myszy albo Ctrl, z czasem odnowienia.
/// Docelowo odblokowywana ulepszeniem: wywołaj Unlock() ze sklepu.
/// </summary>
public class PlayerRocketLauncher : MonoBehaviour
{
    [Header("Odblokowanie")]
    [Tooltip("Na razie domyślnie odblokowana. Docelowo false i Unlock() z ulepszenia.")]
    [SerializeField] private bool unlocked = true;

    [Header("Rakieta")]
    [SerializeField] private Rocket rocketPrefab;
    [Tooltip("Skąd wylatuje rakieta. Puste = pozycja gracza.")]
    [SerializeField] private Transform firePoint;
    [SerializeField, Min(0.1f)] private float cooldown = 5f;
    [SerializeField, Min(1)] private int damage = 3;
    [SerializeField] private float speed = 8f;
    [Tooltip("Promień wybuchu - rani wszystkie ryby w tym zasięgu.")]
    [SerializeField] private float explosionRadius = 1.5f;

    [Header("Dźwięk")]
    [SerializeField] private AudioClip launchSound;
    [SerializeField, Range(0f, 1f)] private float launchVolume = 1f;

    /// <summary>Rakieta odblokowana (np. do pokazania jej w HUD).</summary>
    public event Action Unlocked;

    public bool IsUnlocked => unlocked;
    public float Cooldown => cooldown;
    public float CooldownRemaining { get; private set; }
    public bool IsReady => unlocked && CooldownRemaining <= 0f;
    /// <summary>0 = dopiero wystrzelona, 1 = gotowa. Do paska / kółka w HUD.</summary>
    public float Readiness => cooldown > 0f ? 1f - CooldownRemaining / cooldown : 1f;

    private void Update()
    {
        if (CooldownRemaining > 0f) CooldownRemaining = Mathf.Max(0f, CooldownRemaining - Time.deltaTime);

        if (IsReady && IsFireHeld()) Fire();
    }

    public void Unlock()
    {
        if (unlocked) return;
        unlocked = true;
        CooldownRemaining = 0f;
        Unlocked?.Invoke();
    }

    /// <summary>Np. dla ulepszenia "szybsze przeładowanie".</summary>
    public void SetCooldown(float seconds) => cooldown = Mathf.Max(0.1f, seconds);

    private void Fire()
    {
        if (rocketPrefab == null)
        {
            Debug.LogWarning("PlayerRocketLauncher: nie przypisano Rocket Prefab.");
            return;
        }

        Transform from = firePoint != null ? firePoint : transform;
        Rocket rocket = Instantiate(rocketPrefab, from.position, from.rotation);
        rocket.Initialize(damage, speed, explosionRadius);

        AudioManager.PlaySfx(launchSound, launchVolume);
        CooldownRemaining = cooldown;
    }

    private bool IsFireHeld()
    {
#if ENABLE_INPUT_SYSTEM
        bool mouse = Mouse.current != null && Mouse.current.rightButton.isPressed;
        var kb = Keyboard.current;
        bool ctrl = kb != null && (kb.leftCtrlKey.isPressed || kb.rightCtrlKey.isPressed);
        return mouse || ctrl;
#else
        return Input.GetMouseButton(1) || Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
#endif
    }
}
