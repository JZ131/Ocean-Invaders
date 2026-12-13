using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Ekran wygranej poziomu. Po pokonaniu wszystkich fal (WaveManager.AllWavesCompleted) pokazuje panel
/// z przyciskami "Continue" (np. scena sklepu) i "Menu".
/// Wrzuć na obiekt w Canvasie, który jest ZAWSZE włączony (np. sam Canvas), a panel przypisz w polu Panel.
/// </summary>
public class LevelCompleteUI : MonoBehaviour
{
    /// <summary>
    /// Poziom, który ma się wczytać po sklepie. Ustawiany przy wygranej - sklep może zrobić:
    /// SceneManager.LoadScene(LevelCompleteUI.NextLevelScene);
    /// </summary>
    public static string NextLevelScene { get; private set; }

    [Header("UI")]
    [Tooltip("Panel wygranej - na starcie ukrywany, pokazywany po ostatniej fali.")]
    [SerializeField] private GameObject panel;
    [SerializeField] private TMP_Text titleText;               // opcjonalnie
    [SerializeField] private string title = "Level Complete!";
    [SerializeField] private TMP_Text scoreText;               // opcjonalnie
    [Tooltip("{0} = liczba punktów.")]
    [SerializeField] private string scoreFormat = "Score: {0}";
    [Tooltip("Opcjonalnie - przyciski podepną się same. Można też podpiąć Continue()/GoToMainMenu() w OnClick.")]
    [SerializeField] private Button continueButton;
    [SerializeField] private Button menuButton;

    [Header("Sceny (muszą być na liście scen w Build Profiles)")]
    [Tooltip("Scena po kliknięciu Continue - zwykle sklep.")]
    [SerializeField] private string continueScene = "Upgrades";
    [Tooltip("Poziom, do którego sklep ma przejść dalej. Puste = brak (np. ostatni poziom).")]
    [SerializeField] private string levelAfterShop = "";
    [SerializeField] private string mainMenuScene = "MainMenu";

    [Header("Zachowanie")]
    [SerializeField] private WaveManager waveManager;           // puste = znajdzie sam
    [Tooltip("Ile sekund po ostatniej fali pokazać panel (np. żeby zdążyły spaść ostatnie pickupy).")]
    [SerializeField] private float showDelay = 1.5f;
    [Tooltip("Zatrzymaj grę po pokazaniu panelu.")]
    [SerializeField] private bool pauseGame = true;

    private PlayerHealth player;
    private bool shown;

    private void Awake()
    {
        if (panel != null) panel.SetActive(false);
        if (titleText != null) titleText.text = title;

        if (continueButton != null) continueButton.onClick.AddListener(Continue);
        if (menuButton != null) menuButton.onClick.AddListener(GoToMainMenu);
    }

    private void Start()
    {
        player = FindAnyObjectByType<PlayerHealth>();   // szukamy na starcie - po śmierci obiekt gracza jest wyłączony
        if (waveManager == null) waveManager = FindAnyObjectByType<WaveManager>();
        if (waveManager != null) waveManager.AllWavesCompleted += OnAllWavesCompleted;
        else Debug.LogWarning("LevelCompleteUI: nie znaleziono WaveManager na scenie.");
    }

    private void OnDestroy()
    {
        if (waveManager != null) waveManager.AllWavesCompleted -= OnAllWavesCompleted;
    }

    private void OnAllWavesCompleted() => StartCoroutine(ShowAfterDelay());

    private IEnumerator ShowAfterDelay()
    {
        if (showDelay > 0f) yield return new WaitForSeconds(showDelay);

        // gracz zginął w międzyczasie - zostaje ekran przegranej
        if (player != null && player.IsDead) yield break;

        shown = true;
        NextLevelScene = levelAfterShop;

        if (scoreText != null) scoreText.text = string.Format(scoreFormat, PointsManager.Instance.Points);
        if (panel != null) panel.SetActive(true);
        if (pauseGame) Time.timeScale = 0f;
    }

    /// <summary>Przejście dalej (sklep). Można podpiąć pod OnClick przycisku.</summary>
    public void Continue()
    {
        if (!shown) return;
        shown = false;
        OceanRun.Complete(NextLevelScene);
        Time.timeScale = 1f;
        SceneManager.LoadScene(continueScene);
    }

    /// <summary>Powrót do menu głównego. Można podpiąć pod OnClick przycisku.</summary>
    public void GoToMainMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(mainMenuScene);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => NextLevelScene = null;
}
