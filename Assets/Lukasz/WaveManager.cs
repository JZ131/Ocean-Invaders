using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum WaveMode
{
    Random,     // losowa pozycja na górze, ruch robi sam prefab
    Path,       // każda ryba leci po narysowanej ścieżce (WavePath)
    Formation   // siatka jak w Chicken Invaders (opcjonalnie wejście po ścieżce)
}

public enum SpawnOrder
{
    InOrder,   // najpierw wszystkie z pierwszego wpisu, potem z drugiego... (w formacji: rzędy wg kolejności)
    Shuffled   // losowo wymieszane
}

[Serializable]
public class WaveEnemy
{
    public GameObject prefab;
    [Min(1)] public int count = 5;
}

[Serializable]
public class Wave
{
    public string waveName;

    [Header("Ryby")]
    public List<WaveEnemy> enemies = new List<WaveEnemy>();
    public SpawnOrder order = SpawnOrder.InOrder;
    public float spawnDelay = 0.3f;

    [Header("Tryb ruchu")]
    public WaveMode mode = WaveMode.Random;

    [Header("Path (tylko tryb Path)")]
    public WavePath path;
    [Tooltip("Stop = ryba zatrzymuje się na końcu trasy. Escape = znika (fala może się skończyć bez zabicia jej).")]
    public PathEndAction pathEnd = PathEndAction.Stop;

    [Header("Formation (tylko tryb Formation)")]
    [Tooltip("Opcjonalna trasa wejścia - ryby najpierw ją przelatują, potem zajmują miejsca w siatce.")]
    public WavePath entryPath;
    [Min(1)] public int columns = 6;
    public float spacingX = 1.2f;
    public float spacingY = 1f;
    [Tooltip("Środek górnego rzędu formacji.")]
    public Vector2 formationTopCenter = new Vector2(0f, 3.5f);
    [Tooltip("Prędkość ruchu formacji na boki (jednostki/s). 0 = stoi w miejscu.")]
    public float sideSpeed = 1.5f;
    [Tooltip("Maks. wychylenie formacji od środka w lewo/prawo.")]
    public float sideRange = 2f;
    [Tooltip("Jak szybko formacja opada w dół (jednostki/s). 0 = nie opada.")]
    public float descendSpeed = 0f;
    [Tooltip("Prędkość lotu ryby do swojego slotu. Musi być większa niż sideSpeed.")]
    public float slotFlySpeed = 6f;

    [Header("Wspólne dla ścieżek (Path i Entry Path)")]
    public float pathSpeed = 3f;
    [Tooltip("Obracaj rybę zgodnie z kierunkiem lotu.")]
    public bool rotateToMovement = false;
    [Tooltip("Kierunek, w który patrzy sprite: w prawo 0, w górę -90, w dół 90, w lewo 180.")]
    public float rotationOffset = 0f;
}

public class WaveManager : MonoBehaviour
{
    public List<Wave> waves;

    [Tooltip("Przerwa po pokonaniu fali, zanim ruszy następna. 0 = od razu.")]
    [SerializeField] private float timeBetweenWaves = 1f;
    [SerializeField] private float spawnY = 6f;                 // wysokość spawnu nad ekranem
    [SerializeField] private float randomSpawnHalfWidth = 8f;   // tryb Random: losowy X z zakresu -/+ tej wartości

    /// <summary>Wszystkie fale pokonane - podłącz tu ekran ulepszeń.</summary>
    public event Action AllWavesCompleted;

    private readonly List<GameObject> alive = new List<GameObject>();
    private GameObject currentFormationRoot;

    private void Start()
    {
        StartCoroutine(RunWaves());
    }

    private IEnumerator RunWaves()
    {
        for (int i = 0; i < waves.Count; i++)
        {
            yield return SpawnWave(waves[i]);

            // czekaj, aż wszystkie ryby z fali znikną (zabite albo uciekły przy pathEnd = Escape)
            yield return new WaitUntil(() =>
            {
                alive.RemoveAll(e => e == null);
                return alive.Count == 0;
            });

            if (currentFormationRoot != null) Destroy(currentFormationRoot);
            if (timeBetweenWaves > 0f) yield return new WaitForSeconds(timeBetweenWaves);
        }

        Debug.Log("Wszystkie fale pokonane! Czas na ulepszenia.");
        AllWavesCompleted?.Invoke();
    }

    private IEnumerator SpawnWave(Wave wave)
    {
        List<GameObject> spawnList = BuildSpawnList(wave);
        if (spawnList.Count == 0)
        {
            Debug.LogWarning($"Fala '{wave.waveName}' nie ma przypisanych ryb - pomijam.");
            yield break;
        }

        if (wave.path != null) wave.path.Rebuild();
        if (wave.entryPath != null) wave.entryPath.Rebuild();

        FormationController formation = null;
        if (wave.mode == WaveMode.Formation)
        {
            var root = new GameObject("Formation_" + wave.waveName);
            formation = root.AddComponent<FormationController>();
            formation.Setup(wave.formationTopCenter, wave.sideSpeed, wave.sideRange, wave.descendSpeed);
            currentFormationRoot = root;
        }

        for (int i = 0; i < spawnList.Count; i++)
        {
            alive.Add(SpawnEnemy(wave, spawnList[i], i, spawnList.Count, formation));

            // bez czekania po ostatniej rybie
            if (i < spawnList.Count - 1 && wave.spawnDelay > 0f)
                yield return new WaitForSeconds(wave.spawnDelay);
        }
    }

    private List<GameObject> BuildSpawnList(Wave wave)
    {
        var list = new List<GameObject>();
        foreach (var e in wave.enemies)
        {
            if (e == null || e.prefab == null) continue;
            for (int i = 0; i < e.count; i++) list.Add(e.prefab);
        }

        if (wave.order == SpawnOrder.Shuffled)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
        return list;
    }

    private GameObject SpawnEnemy(Wave wave, GameObject prefab, int index, int total, FormationController formation)
    {
        switch (wave.mode)
        {
            case WaveMode.Path:
                if (wave.path == null)
                {
                    Debug.LogWarning($"Fala '{wave.waveName}': tryb Path, ale brak ścieżki - spawn losowy.");
                    break;
                }
                GameObject p = Instantiate(prefab, wave.path.GetPoint(0f), Quaternion.identity);
                p.AddComponent<PathFollower>().Begin(wave.path, wave.pathSpeed, wave.rotateToMovement, wave.rotationOffset, wave.pathEnd);
                return p;

            case WaveMode.Formation:
                Vector2 slot = SlotOffset(wave, index, total);

                // start: początek trasy wejścia, a bez niej - nad ekranem, nad swoim slotem
                Vector3 start = wave.entryPath != null
                    ? wave.entryPath.GetPoint(0f)
                    : new Vector3(wave.formationTopCenter.x + slot.x, spawnY, 0f);

                GameObject f = Instantiate(prefab, start, Quaternion.identity);
                f.AddComponent<FormationMember>().Setup(formation, slot, wave.slotFlySpeed,
                    wave.entryPath, wave.pathSpeed, wave.rotateToMovement, wave.rotationOffset);
                return f;
        }

        // Random
        Vector2 pos = new Vector2(UnityEngine.Random.Range(-randomSpawnHalfWidth, randomSpawnHalfWidth), spawnY);
        return Instantiate(prefab, pos, Quaternion.identity);
    }

    /// <summary>Slot w siatce: rzędy od góry, ostatni (niepełny) rząd wyśrodkowany.</summary>
    private Vector2 SlotOffset(Wave wave, int index, int total)
    {
        int columns = Mathf.Max(1, wave.columns);
        int row = index / columns;
        int col = index % columns;
        int inRow = Mathf.Min(columns, total - row * columns);

        float x = (col - (inRow - 1) / 2f) * wave.spacingX;
        float y = -row * wave.spacingY;
        return new Vector2(x, y);
    }
}