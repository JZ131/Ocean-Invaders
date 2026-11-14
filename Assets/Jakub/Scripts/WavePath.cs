using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Ścieżka fali. Punkty to DZIECI tego obiektu: przeciągaj je w Scene View,
/// Ctrl+D na dziecku dodaje kolejny punkt (kolejność w hierarchii = kolejność na trasie).
/// Pierwszy punkt (większa kula) to start.
/// </summary>
public class WavePath : MonoBehaviour
{
    [SerializeField] private bool smooth = true;                 // gładka krzywa (Catmull-Rom) zamiast łamanej
    [SerializeField] private bool closedLoop = false;            // zapętlona trasa (np. kółko) - ryby krążą aż zginą
    [SerializeField, Range(4, 30)] private int samplesPerSegment = 12;
    [SerializeField] private Color gizmoColor = Color.cyan;

    private readonly List<Vector3> samples = new List<Vector3>();
    private readonly List<float> cumulative = new List<float>(); // cumulative[i] = długość trasy od startu do samples[i]

    public bool ClosedLoop => closedLoop;
    public float Length { get; private set; }

    private void Awake() => Rebuild();

    /// <summary>Przelicza trasę z aktualnych pozycji dzieci.</summary>
    public void Rebuild()
    {
        var pts = new List<Vector3>();
        foreach (Transform child in transform) pts.Add(child.position);
        BuildSamples(pts);
    }

    /// <summary>Punkt na trasie po przebyciu danego dystansu (w jednostkach Unity).</summary>
    public Vector3 GetPoint(float distance)
    {
        if (samples.Count == 0) return transform.position;
        if (Length <= 0.0001f) return samples[0];

        distance = closedLoop ? Mathf.Repeat(distance, Length) : Mathf.Clamp(distance, 0f, Length);

        // wyszukiwanie binarne segmentu
        int lo = 0, hi = cumulative.Count - 1;
        while (hi - lo > 1)
        {
            int mid = (lo + hi) / 2;
            if (cumulative[mid] < distance) lo = mid; else hi = mid;
        }

        float segLen = cumulative[hi] - cumulative[lo];
        float t = segLen > 0.0001f ? (distance - cumulative[lo]) / segLen : 0f;
        return Vector3.Lerp(samples[lo], samples[hi], t);
    }

    private void BuildSamples(List<Vector3> pts)
    {
        samples.Clear();
        cumulative.Clear();
        Length = 0f;

        int n = pts.Count;
        if (n < 2) return;

        int segments = closedLoop ? n : n - 1;
        int steps = smooth ? samplesPerSegment : 1;

        for (int i = 0; i < segments; i++)
        {
            Vector3 p0 = pts[WrapIndex(i - 1, n)];
            Vector3 p1 = pts[i];
            Vector3 p2 = pts[(i + 1) % n];
            Vector3 p3 = pts[WrapIndex(i + 2, n)];

            for (int s = 0; s < steps; s++)
            {
                float t = s / (float)steps;
                AddSample(smooth ? CatmullRom(p0, p1, p2, p3, t) : Vector3.Lerp(p1, p2, t));
            }
        }

        AddSample(closedLoop ? pts[0] : pts[n - 1]);
    }

    private int WrapIndex(int i, int n) => closedLoop ? ((i % n) + n) % n : Mathf.Clamp(i, 0, n - 1);

    private void AddSample(Vector3 p)
    {
        if (samples.Count > 0) Length += Vector3.Distance(samples[samples.Count - 1], p);
        samples.Add(p);
        cumulative.Add(Length);
    }

    private static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
    {
        float t2 = t * t;
        float t3 = t2 * t;
        return 0.5f * ((2f * p1)
                     + (-p0 + p2) * t
                     + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2
                     + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
    }

    private void OnDrawGizmos()
    {
        if (!Application.isPlaying) Rebuild();   // w edytorze odświeżaj trasę na bieżąco

        Gizmos.color = gizmoColor;
        for (int i = 1; i < samples.Count; i++)
            Gizmos.DrawLine(samples[i - 1], samples[i]);

        int idx = 0;
        foreach (Transform child in transform)
        {
            Gizmos.DrawSphere(child.position, idx == 0 ? 0.25f : 0.12f);
            idx++;
        }
    }
}