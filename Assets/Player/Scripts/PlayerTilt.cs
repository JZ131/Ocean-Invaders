using UnityEngine;

/// <summary>
/// Efekt ruchu łodzi (tylko grafika):
/// - przechył na boki przy ruchu w lewo / prawo,
/// - lekki przechył przód / tył przy ruchu w górę / dół,
/// - obrót wokół osi Y przy zmianie kierunku, żeby góra łodzi była po stronie, w którą płynie.
/// Wrzuć na obiekt Player i przypisz dziecko z grafiką (Visual). Obiektu głównego nie obraca,
/// więc fizyka i punkty wystrzału zostają bez zmian.
/// </summary>
public class PlayerTilt : MonoBehaviour
{
    [Tooltip("Dziecko z grafiką łodzi (SpriteRenderer). Nie obiekt główny z Rigidbody.")]
    [SerializeField] private Transform visual;

    [Header("Przechył")]
    [Tooltip("Prędkość (jednostki/s), przy której przechył jest maksymalny. Zwykle = prędkość łodzi.")]
    [SerializeField] private float speedForFullTilt = 7f;
    [Tooltip("Maks. przechył na boki (stopnie).")]
    [SerializeField] private float maxSideTilt = 15f;
    [Tooltip("Maks. przechył przód / tył przy ruchu w pionie (stopnie). 0 = wyłączony.")]
    [SerializeField] private float maxVerticalTilt = 8f;
    [Tooltip("Jak szybko łódź wchodzi w przechył i z niego wraca (większe = szybciej).")]
    [SerializeField] private float tiltSmoothing = 8f;

    [Header("Obrót przy zmianie kierunku")]
    [Tooltip("Zaznacz, jeśli w spoczynku góra łodzi jest po LEWEJ stronie (wtedy obrót następuje przy ruchu w prawo).")]
    [SerializeField] private bool topOnLeftByDefault = false;
    [Tooltip("Prędkość obrotu wokół osi Y (stopnie/s).")]
    [SerializeField] private float turnSpeed = 720f;
    [Tooltip("Minimalna prędkość w poziomie (jednostki/s), od której łódź się odwraca.")]
    [SerializeField] private float minTurnSpeed = 0.5f;

    private Quaternion baseRotation;   // obrót grafiki ustawiony w prefabie (np. 270 na osi Z)
    private Vector3 lastPos;
    private Vector2 smoothedVelocity;
    private float yaw;                 // 0 = domyślna strona, 180 = odwrócona
    private float targetYaw;

    private void Awake()
    {
        if (visual == null)
        {
            var sr = GetComponentInChildren<SpriteRenderer>();
            if (sr != null && sr.transform != transform) visual = sr.transform;
        }

        if (visual == null)
            Debug.LogWarning("PlayerTilt: przypisz dziecko z grafiką (Visual). Obiekt główny nie może być obracany.");
        else
            baseRotation = visual.localRotation;

        lastPos = transform.position;
    }

    // LateUpdate: po ruchu łodzi w tej klatce
    private void LateUpdate()
    {
        if (visual == null) return;

        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        Vector2 velocity = (transform.position - lastPos) / dt;
        lastPos = transform.position;
        smoothedVelocity = Vector2.Lerp(smoothedVelocity, velocity, 1f - Mathf.Exp(-tiltSmoothing * dt));

        // przechył: w prawo -> pochylenie w prawo (zgodnie z ruchem wskazówek zegara)
        float vx = Mathf.Clamp(smoothedVelocity.x / speedForFullTilt, -1f, 1f);
        float vy = Mathf.Clamp(smoothedVelocity.y / speedForFullTilt, -1f, 1f);
        float sideTilt = -vx * maxSideTilt;
        float verticalTilt = vy * maxVerticalTilt;

        // kierunek: odwracamy dopiero przy wyraźnym ruchu w bok
        if (Mathf.Abs(velocity.x) > minTurnSpeed)
        {
            bool movingLeft = velocity.x < 0f;
            bool flipped = topOnLeftByDefault ? !movingLeft : movingLeft;
            targetYaw = flipped ? 180f : 0f;
        }
        yaw = Mathf.MoveTowards(yaw, targetYaw, turnSpeed * dt);

        visual.localRotation =
            Quaternion.Euler(0f, 0f, sideTilt) *
            Quaternion.Euler(verticalTilt, 0f, 0f) *
            Quaternion.Euler(0f, yaw, 0f) *
            baseRotation;
    }
}
