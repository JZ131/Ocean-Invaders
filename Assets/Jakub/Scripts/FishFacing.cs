using UnityEngine;

/// <summary>
/// Odwraca rybę w poziomie, gdy płynie w lewo / w prawo.
/// Dodaj do prefabu ryby. Działa niezależnie od tego, co ją porusza (ścieżka, formacja, nurkowanie).
/// </summary>
public class FishFacing : MonoBehaviour
{
    public enum FlipMethod
    {
        SpriteFlipX,  // zwykły sprite: zaznacza Flip X w SpriteRendererze
        ScaleX        // ryba z kośćmi (Sprite Skin) albo z kilku sprite'ów: odwraca skalę X obiektu Visual
    }

    [Tooltip("Zaznacz, jeśli ryba jest narysowana patrząc w prawo. Odznacz, jeśli w lewo.")]
    [SerializeField] private bool facesRightByDefault = true;
    [SerializeField] private FlipMethod method = FlipMethod.SpriteFlipX;

    [Tooltip("SpriteFlipX: SpriteRenderer do odwracania. Puste = pierwszy znaleziony w dzieciach.")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [Tooltip("ScaleX: obiekt z grafiką (np. dziecko Visual). Nie dawaj tu obiektu głównego z colliderem.")]
    [SerializeField] private Transform visual;

    [Tooltip("Minimalna prędkość w poziomie (jednostki/s), od której ryba się odwraca. Chroni przed migotaniem.")]
    [SerializeField] private float minSpeed = 0.2f;

    private float lastX;
    private float baseScaleX = 1f;

    private void Awake()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (visual != null) baseScaleX = Mathf.Abs(visual.localScale.x);
        lastX = transform.position.x;
    }

    // LateUpdate: po tym, jak wszystkie skrypty ruchu przesunęły rybę w tej klatce
    private void LateUpdate()
    {
        float x = transform.position.x;
        float dt = Time.deltaTime;
        float velocityX = dt > 0f ? (x - lastX) / dt : 0f;
        lastX = x;

        if (Mathf.Abs(velocityX) < minSpeed) return;   // stoi / płynie w pionie - zostaw jak jest

        bool movingRight = velocityX > 0f;
        bool flip = movingRight != facesRightByDefault;
        Apply(flip);
    }

    private void Apply(bool flip)
    {
        if (method == FlipMethod.SpriteFlipX)
        {
            if (spriteRenderer != null) spriteRenderer.flipX = flip;
        }
        else if (visual != null)
        {
            Vector3 s = visual.localScale;
            s.x = flip ? -baseScaleX : baseScaleX;
            visual.localScale = s;
        }
    }
}