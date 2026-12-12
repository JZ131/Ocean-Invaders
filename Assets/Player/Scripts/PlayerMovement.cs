using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Ruch łodzi: strzałki / WASD albo myszka (łódź płynie do kursora).
/// Sterowanie przełącza się samo: ruszasz myszką -> myszka, wciskasz klawisz -> klawiatura.
/// Łódź nie wypływa poza ekran.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Klawiatura (strzałki / WASD)")]
    [SerializeField] private float keyboardSpeed = 7f;

    [Header("Myszka")]
    [SerializeField] private bool allowMouse = true;
    [Tooltip("Jak szybko łódź płynie do kursora (jednostki/s).")]
    [SerializeField] private float mouseFollowSpeed = 12f;
    [Tooltip("O ile pikseli trzeba ruszyć myszką, żeby przejęła sterowanie od klawiatury.")]
    [SerializeField] private float mouseActivatePixels = 2f;

    [Header("Granice ruchu")]
    [SerializeField] private Camera cam;   // puste = Camera.main
    [Tooltip("Odstęp od krawędzi ekranu (połowa rozmiaru łodzi).")]
    [SerializeField] private Vector2 padding = new Vector2(0.6f, 0.6f);

    private Rigidbody2D rb;
    private Vector2 keyboardDir;
    private bool usingMouse;
    private Vector2 mouseTarget;
#if !ENABLE_INPUT_SYSTEM
    private Vector3 lastMousePos;
#endif

    /// <summary>Mnożnik prędkości - np. dla ulepszenia "szybkość" (1 = bazowa).</summary>
    public float SpeedMultiplier { get; set; } = 1f;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        // Dynamic bez grawitacji: wykrywa triggery wrogów, pocisków i pickupów (które są Kinematic)
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;

        if (cam == null) cam = Camera.main;
        mouseTarget = rb.position;
    }

    private void Update()
    {
        keyboardDir = ReadKeyboard();
        if (keyboardDir != Vector2.zero) usingMouse = false;

        if (allowMouse && cam != null && ReadMouse(out Vector2 screenPos, out bool moved))
        {
            if (moved) usingMouse = true;
            if (usingMouse) mouseTarget = cam.ScreenToWorldPoint(screenPos);
        }
    }

    private void FixedUpdate()
    {
        Vector2 pos = rb.position;
        Vector2 next = usingMouse
            ? Vector2.MoveTowards(pos, mouseTarget, mouseFollowSpeed * SpeedMultiplier * Time.fixedDeltaTime)
            : pos + keyboardDir * keyboardSpeed * SpeedMultiplier * Time.fixedDeltaTime;

        rb.MovePosition(ClampToScreen(next));
    }

    private Vector2 ClampToScreen(Vector2 p)
    {
        if (cam == null || !cam.orthographic) return p;

        Vector2 c = cam.transform.position;
        float halfH = cam.orthographicSize;
        float halfW = halfH * cam.aspect;

        float minX = c.x - halfW + padding.x;
        float maxX = c.x + halfW - padding.x;
        float minY = c.y - halfH + padding.y;
        float maxY = c.y + halfH - padding.y;

        return new Vector2(Mathf.Clamp(p.x, minX, maxX), Mathf.Clamp(p.y, minY, maxY));
    }

    private Vector2 ReadKeyboard()
    {
        float x = 0f, y = 0f;
#if ENABLE_INPUT_SYSTEM
        var kb = Keyboard.current;
        if (kb == null) return Vector2.zero;
        if (kb.leftArrowKey.isPressed || kb.aKey.isPressed) x -= 1f;
        if (kb.rightArrowKey.isPressed || kb.dKey.isPressed) x += 1f;
        if (kb.downArrowKey.isPressed || kb.sKey.isPressed) y -= 1f;
        if (kb.upArrowKey.isPressed || kb.wKey.isPressed) y += 1f;
#else
        if (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A)) x -= 1f;
        if (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D)) x += 1f;
        if (Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.S)) y -= 1f;
        if (Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.W)) y += 1f;
#endif
        Vector2 dir = new Vector2(x, y);
        return dir.sqrMagnitude > 1f ? dir.normalized : dir;   // po skosie nie szybciej
    }

    private bool ReadMouse(out Vector2 screenPos, out bool moved)
    {
#if ENABLE_INPUT_SYSTEM
        var mouse = Mouse.current;
        if (mouse == null) { screenPos = default; moved = false; return false; }
        screenPos = mouse.position.ReadValue();
        moved = mouse.delta.ReadValue().sqrMagnitude > mouseActivatePixels * mouseActivatePixels;
#else
        screenPos = Input.mousePosition;
        moved = (Input.mousePosition - lastMousePos).sqrMagnitude > mouseActivatePixels * mouseActivatePixels;
        lastMousePos = Input.mousePosition;
#endif
        return true;
    }
}
