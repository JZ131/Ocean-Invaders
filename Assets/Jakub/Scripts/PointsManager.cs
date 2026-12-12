using System;
using UnityEngine;

/// <summary>
/// Waluta na ulepszenia. Jeden obiekt na całą grę - przetrwa zmianę sceny (DontDestroyOnLoad).
/// Nie trzeba go wstawiać na scenę: tworzy się sam przy pierwszym użyciu,
/// więc można odpalić Play z dowolnej sceny.
/// </summary>
public class PointsManager : MonoBehaviour
{
    private static PointsManager instance;
    private static bool quitting;

    /// <summary>Wywoływane przy każdej zmianie liczby punktów (nowa wartość).</summary>
    public static event Action<int> PointsChanged;

    [SerializeField] private int startingPoints = 0;

    public int Points { get; private set; }

    public static PointsManager Instance
    {
        get
        {
            if (instance == null && !quitting)
            {
                instance = FindAnyObjectByType<PointsManager>();
                if (instance == null)
                    instance = new GameObject("PointsManager").AddComponent<PointsManager>();
            }
            return instance;
        }
    }

    // reset statyków przy starcie Play (ważne, gdy w projekcie wyłączony jest Domain Reload)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        instance = null;
        quitting = false;
        PointsChanged = null;
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);   // druga kopia (np. manager wstawiony na kilka scen) - zostaje pierwsza
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
        Points = startingPoints;
    }

    private void OnApplicationQuit() => quitting = true;

    public void AddPoints(int amount)
    {
        if (amount <= 0) return;
        Points += amount;
        PointsChanged?.Invoke(Points);
    }

    /// <summary>Do sklepu z ulepszeniami: odejmuje punkty, jeśli gracza stać.</summary>
    public bool TrySpend(int cost)
    {
        if (cost < 0 || Points < cost) return false;
        Points -= cost;
        PointsChanged?.Invoke(Points);
        return true;
    }

    /// <summary>Ustawia dokładną liczbę punktów (np. przywrócenie stanu sprzed poziomu przy restarcie).</summary>
    public void SetPoints(int value)
    {
        Points = Mathf.Max(0, value);
        PointsChanged?.Invoke(Points);
    }

    /// <summary>Np. przy nowej grze.</summary>
    public void ResetPoints()
    {
        Points = startingPoints;
        PointsChanged?.Invoke(Points);
    }
}