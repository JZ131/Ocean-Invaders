using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Ekran przegranej. Po śmierci gracza pokazuje panel z napisem i przyciskami
/// "Restart" (ten sam poziom od nowa) i "Menu" (scena menu głównego).
/// Wrzuć na obiekt w Canvasie, który jest ZAWSZE włączony (np. sam Canvas), a panel przypisz w polu Panel.
/// </summary>
public class GameOverUI : MonoBehaviour
{
    [Header("UI")]
    [Tooltip("Panel przegranej - na starcie ukrywany, pokazywany po śmierci gracza.")]
    [SerializeField] private GameObject panel;
    [SerializeField] private TMP_Text titleText;               // opcjonalnie
    [SerializeField] private string title = "Game Over";
    [Tooltip("Opcjonalnie - przyciski podepną się same. Można też podpiąć Restart()/GoToMainMenu() w OnClick.")]
    [SerializeField] private Button restartButton;
    [SerializeField] private Button menuButton;

    [Header("Zachowanie")]
    [SerializeField] private PlayerHealth player;               // puste = znajdzie sam
    [Tooltip("Ile sekund po śmierci pokazać panel (np. żeby zdążył zagrać dźwięk / wybuch).")]
    [SerializeField] private float showDelay = 1f;
    [Tooltip("Zatrzymaj grę (ryby, pociski) po pokazaniu panelu.")]
    [SerializeField] private bool pauseGame = true;
    [Tooltip("Przy restarcie przywróć punkty sprzed poziomu (żeby nie dało się farmić punktów, ginąc).")]
    [SerializeField] private bool restorePointsOnRestart = true;
    [Tooltip("Nazwa sceny menu głównego (musi być na liście scen w Build Profiles).")]
    [SerializeField] private string mainMenuScene = "MainMenu";

    private int pointsAtLevelStart;
    private static int? pointsToRestore;   // przeżywa przeładowanie sceny

    private void Awake()
    {
        Time.timeScale = 1f;   // na wypadek wejścia na scenę z zatrzymaną grą
        if (panel != null) panel.SetActive(false);
        if (titleText != null) titleText.text = title;

        if (restartButton != null) restartButton.onClick.AddListener(Restart);
        if (menuButton != null) menuButton.onClick.AddListener(GoToMainMenu);
    }

    private void Start()
    {
        if (pointsToRestore.HasValue)
        {
            PointsManager.Instance.SetPoints(pointsToRestore.Value);
            pointsToRestore = null;
        }
        pointsAtLevelStart = PointsManager.Instance.Points;

        if (player == null) player = FindAnyObjectByType<PlayerHealth>();
        if (player != null) player.Died += OnPlayerDied;
        else Debug.LogWarning("GameOverUI: nie znaleziono PlayerHealth na scenie.");
    }

    private void OnDestroy()
    {
        if (player != null) player.Died -= OnPlayerDied;
    }

    private void OnPlayerDied() => StartCoroutine(ShowAfterDelay());

    private IEnumerator ShowAfterDelay()
    {
        if (showDelay > 0f) yield return new WaitForSeconds(showDelay);

        if (panel != null) panel.SetActive(true);
        if (pauseGame) Time.timeScale = 0f;
    }

    /// <summary>Ten sam poziom od nowa. Można podpiąć pod OnClick przycisku.</summary>
    public void Restart()
    {
        if (restorePointsOnRestart) pointsToRestore = pointsAtLevelStart;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    /// <summary>Powrót do menu głównego. Można podpiąć pod OnClick przycisku.</summary>
    public void GoToMainMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(mainMenuScene);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => pointsToRestore = null;
}
