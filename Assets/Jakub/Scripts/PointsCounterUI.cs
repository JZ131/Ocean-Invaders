using TMPro;
using UnityEngine;

/// <summary>
/// Wyświetla liczbę punktów z PointsManager. Wrzuć na obiekt z TextMeshPro - Text (UI) w Canvasie.
/// Każda scena może mieć własny Canvas z licznikiem - punkty i tak trzyma PointsManager.
/// </summary>
[RequireComponent(typeof(TMP_Text))]
public class PointsCounterUI : MonoBehaviour
{
    [Tooltip("{0} zostanie zamienione na liczbę punktów.")]
    [SerializeField] private string format = "Punkty: {0}";

    private TMP_Text label;

    private void Awake()
    {
        label = GetComponent<TMP_Text>();
    }

    private void OnEnable()
    {
        PointsManager.PointsChanged += Refresh;
        Refresh(PointsManager.Instance.Points);   // od razu pokaż aktualny stan (np. po zmianie sceny)
    }

    private void OnDisable()
    {
        PointsManager.PointsChanged -= Refresh;
    }

    private void Refresh(int points)
    {
        label.text = string.Format(format, points);
    }
}