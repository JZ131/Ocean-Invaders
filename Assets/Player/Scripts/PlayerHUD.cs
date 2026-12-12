using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// HUD gracza: życie i gotowość rakiety. Wrzuć na obiekt w Canvasie i przypisz teksty.
/// Wszystkie pola UI są opcjonalne - użyj tylko tych, które masz.
/// </summary>
public class PlayerHUD : MonoBehaviour
{
    [Header("Gracz (puste = znajdzie sam)")]
    [SerializeField] private PlayerHealth health;
    [SerializeField] private PlayerRocketLauncher rocketLauncher;

    [Header("Życie")]
    [SerializeField] private TMP_Text healthText;
    [Tooltip("{0} = aktualne życie")]
    [SerializeField] private string healthFormat = "Health: {0}";

    [Header("Rakieta")]
    [Tooltip("Obiekt z całym wskaźnikiem rakiety - ukrywany, gdy rakieta jest zablokowana.")]
    [SerializeField] private GameObject rocketGroup;
    [SerializeField] private TMP_Text rocketText;
    [SerializeField] private string rocketReadyText = "Rocket: Ready";
    [Tooltip("{0} = pozostałe sekundy.")]
    [SerializeField] private string rocketCooldownFormat = "Rocket: {0:0.0} s";
    [Tooltip("Opcjonalny Image z Image Type = Filled - napełnia się, gdy rakieta się ładuje.")]
    [SerializeField] private Image rocketFill;
    [SerializeField] private Color readyColor = Color.white;
    [SerializeField] private Color cooldownColor = new Color(1f, 1f, 1f, 0.5f);

    private void Start()
    {
        if (health == null) health = FindAnyObjectByType<PlayerHealth>();
        if (rocketLauncher == null) rocketLauncher = FindAnyObjectByType<PlayerRocketLauncher>();

        if (health != null)
        {
            health.HealthChanged += OnHealthChanged;
            OnHealthChanged(health.CurrentHealth, health.MaxHealth);
        }
        else if (healthText != null)
        {
            healthText.text = string.Empty;
        }
    }

    private void OnDestroy()
    {
        if (health != null) health.HealthChanged -= OnHealthChanged;
    }

    private void OnHealthChanged(int current, int max)
    {
        if (healthText != null) healthText.text = string.Format(healthFormat, current, max);
    }

    private void Update()
    {
        bool showRocket = rocketLauncher != null && rocketLauncher.IsUnlocked;
        if (rocketGroup != null && rocketGroup.activeSelf != showRocket) rocketGroup.SetActive(showRocket);
        if (!showRocket) return;

        bool ready = rocketLauncher.IsReady;

        if (rocketText != null)
        {
            rocketText.text = ready
                ? rocketReadyText
                : string.Format(rocketCooldownFormat, rocketLauncher.CooldownRemaining);
            rocketText.color = ready ? readyColor : cooldownColor;
        }

        if (rocketFill != null)
        {
            rocketFill.fillAmount = rocketLauncher.Readiness;
            rocketFill.color = ready ? readyColor : cooldownColor;
        }
    }
}
