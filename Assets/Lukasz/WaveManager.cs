using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum WaveMode
{
    Random,     // ryby wpływają z góry i pływają losowo po ekranie (np. bossowie)
    Path,       // każda ryba leci po narysowanej ścieżce (WavePath)
    Formation   // siatka jak w Chicken Invaders (opcjonalnie wejście po ścieżce)
}

public enum SpawnOrder
{
    InOrder,   // najpierw wszystkie z pierwszego wpisu, potem z drugiego... (w formacji: rzędy wg kolejności)
    Shuffled   // losowo wymieszane
}

public enum FormationEndAction
{
    DiveDown,  // ryby szybko odpływają w dół i znikają pod ekranem
    Vanish     // ryby po prostu znikają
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
    [Tooltip("Gdy wszystkie ryby wpłyną na ekran, zatrzymują się w obecnym kształcie i cała grupa odbija się na boki.")]
    public bool groupBounceOnScreen = false;

    [Header("Formation (tylko tryb Formation)")]
    [Tooltip("Opcjonalna trasa wejścia - ryby najpierw ją przelatują, potem zajmują miejsca w siatce.")]
    public WavePath entryPath;
    [Min(1)] public int columns = 6;
    public float spacingX = 1.2f;
    public float spacingY = 1f;
    [Tooltip("Środek górnego rzędu formacji.")]
    public Vector2 formationTopCenter = new Vector2(0f, 3.5f);
    [Tooltip("Prędkość lotu ryby do swojego miejsca w siatce.")]
    public float slotFlySpeed = 6f;
    [Tooltip("Pierwsze ryby zajmują dolny rząd, kolejne coraz wyższe. Odznaczone = od górnego rzędu w dół.")]
    public bool fillFromBottom = true;

    [Header("Ruch grupy (Formation i Path z Group Bounce)")]
    [Tooltip("Prędkość ruchu grupy na boki (jednostki/s). 0 = stoi w miejscu.")]
    public float sideSpeed = 1.5f;
    [Tooltip("Odbijaj się od krawędzi ekranu (liczone z kamery i szerokości grupy). Wtedy Side Range jest ignorowane.")]
    public bool bounceOffScreenEdges = true;
    [Tooltip("Odstęp skrajnych ryb od krawędzi ekranu przy odbijaniu.")]
    public float edgeMargin = 0.6f;
    [Tooltip("Maks. wychylenie grupy w lewo/prawo od miejsca startu (gdy nie odbija się od krawędzi ekranu).")]
    public float sideRange = 2f;
    [Tooltip("Jak szybko grupa opada w dół podczas odbijania (jednostki/s). 0 = nie opada.")]
    public float descendSpeed = 0f;

    [Header("Random (tylko tryb Random)")]
    [Tooltip("Prędkość pływania (jednostki/s). Każda ryba dostaje lekko losową wartość wokół tej.")]
    public float swimSpeed = 2.5f;
    [Tooltip("Jaką część ekranu (licząc od góry) ryby wykorzystują do pływania. 1 = cały ekran.")]
    [Range(0.1f, 1f)] public float swimAreaHeight = 0.6f;
    [Tooltip("Odstęp obszaru pływania od krawędzi ekranu. Dla dużych ryb (bossów) zwiększ.")]
    public float swimMargin = 1f;
    [Tooltip("Krótka przerwa po dopłynięciu do punktu (losowo między min a max, w sekundach).")]
    [Min(0f)] public float swimPauseMin = 0.3f;
    [Min(0f)] public float swimPauseMax = 1.2f;

    [Header("Koniec grupy (Formation, Path z Group Bounce, Random)")]
    [Tooltip("Po ilu sekundach od rozpoczęcia odbijania (Random: od wypuszczenia ostatniej ryby) fala się kończy. 0 = trwa, aż wszystkie zginą.")]
    [Min(0f)] public float formationDuration = 0f;
    public FormationEndAction formationEnd = FormationEndAction.DiveDown;
    [Tooltip("Prędkość odpływu w dół (DiveDown).")]
    public float diveSpeed = 10f;
    [Tooltip("Odstęp między kolejnymi rybami przy zakończeniu, daje efekt fali. 0 = wszystkie naraz.")]
    [Min(0f)] public float endStagger = 0.05f;

    [Header("Wspólne dla ścieżek (Path i Entry Path)")]
    public float pathSpeed = 3f;
}

public class WaveManager : MonoBehaviour
{
    public List<Wave> waves;

    [Tooltip("Przerwa po pokonaniu fali, zanim ruszy następna. 0 = od razu.")]
    [SerializeField] private float timeBetweenWaves = 1f;
    [SerializeField] private float spawnY = 6f;                 // wysokość spawnu nad ekranem
    [SerializeField] private float despawnY = -7f;              // poniżej tej wysokości nurkujące ryby znikają
    [SerializeField] private float randomSpawnHalfWidth = 8f;   // tryb Random bez kamery ortograficznej: zakres X -/+ tej wartości
    [Tooltip("Jak głęboko ryba musi wpłynąć w ekran, żeby liczyła się jako 'na ekranie' (Group Bounce).")]
    [SerializeField] private float onScreenInset = 0.4f;
    [SerializeField] private Camera cam;                        // do krawędzi ekranu; puste = Camera.main

    [Header("Dźwięk")]
    [SerializeField] private AudioClip waveStartSound;          // nadchodząca nowa fala
    [SerializeField, Range(0f, 1f)] private float waveStartVolume = 1f;
    [Tooltip("Ile sekund po dźwięku zaczynają się pojawiać ryby.")]
    [SerializeField] private float delayAfterWaveSound = 0.5f;

    /// <summary>Rusza fala o podanym indeksie (od 0) - np. do napisu "Fala 2" na ekranie.</summary>
    public event Action<int> WaveStarted;

    /// <summary>Wszystkie fale pokonane - podłącz tu ekran ulepszeń.</summary>
    public event Action AllWavesCompleted;

    private readonly List<GameObject> alive = new List<GameObject>();
    private FormationController currentGroup;
    private Coroutine groupRoutine;

    private void Awake()
    {
        if (cam == null) cam = Camera.main;
    }

    private void Start()
    {
        StartCoroutine(RunWaves());
    }

    private IEnumerator RunWaves()
    {
        for (int i = 0; i < waves.Count; i++)
        {
            Wave wave = waves[i];

            WaveStarted?.Invoke(i);
            if (waveStartSound != null)
            {
                AudioManager.PlaySfx(waveStartSound, waveStartVolume);
                if (delayAfterWaveSound > 0f) yield return new WaitForSeconds(delayAfterWaveSound);
            }

            yield return SpawnWave(wave);

            groupRoutine = StartCoroutine(GroupPhase(wave));

            // czekaj, aż wszystkie ryby z fali znikną (zabite, uciekły albo grupa się zakończyła)
            yield return new WaitUntil(() =>
            {
                alive.RemoveAll(e => e == null);
                return alive.Count == 0;
            });

            if (groupRoutine != null) { StopCoroutine(groupRoutine); groupRoutine = null; }
            if (currentGroup != null) { Destroy(currentGroup.gameObject); currentGroup = null; }

            if (timeBetweenWaves > 0f) yield return new WaitForSeconds(timeBetweenWaves);
        }

        Debug.Log("Wszystkie fale pokonane! Czas na ulepszenia.");
        AllWavesCompleted?.Invoke();
    }

    // ---------- spawn ----------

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

        if (wave.mode == WaveMode.Formation)
            currentGroup = CreateGroup(wave, wave.formationTopCenter);

        for (int i = 0; i < spawnList.Count; i++)
        {
            alive.Add(SpawnEnemy(wave, spawnList[i], i, spawnList.Count));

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

    private GameObject SpawnEnemy(Wave wave, GameObject prefab, int index, int total)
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
                p.AddComponent<PathFollower>().Begin(wave.path, wave.pathSpeed, wave.pathEnd);
                return p;

            case WaveMode.Formation:
                Vector2 slot = SlotOffset(wave, index, total);

                // start: początek trasy wejścia, a bez niej - nad ekranem, już w kształcie siatki
                // (cała siatka przesunięta w górę tak, żeby jej najniższy rząd startował na spawnY)
                Vector3 start;
                if (wave.entryPath != null)
                {
                    start = wave.entryPath.GetPoint(0f);
                }
                else
                {
                    int rows = Mathf.CeilToInt(total / (float)Mathf.Max(1, wave.columns));
                    float lowestRowY = wave.formationTopCenter.y - (rows - 1) * wave.spacingY;
                    float lift = Mathf.Max(0f, spawnY - lowestRowY);
                    start = new Vector3(wave.formationTopCenter.x + slot.x, wave.formationTopCenter.y + slot.y + lift, 0f);
                }

                GameObject f = Instantiate(prefab, start, Quaternion.identity);
                f.AddComponent<FormationMember>().Setup(currentGroup, slot, wave.slotFlySpeed,
                    wave.entryPath, wave.pathSpeed);
                return f;
        }

        // Random: wpływa z góry nad losowym miejscem obszaru i pływa po nim losowo
        Rect area = SwimArea(wave);
        Vector2 pos = new Vector2(UnityEngine.Random.Range(area.xMin, area.xMax), spawnY);
        GameObject r = Instantiate(prefab, pos, Quaternion.identity);
        r.AddComponent<RandomSwimmer>().Setup(area, wave.swimSpeed, wave.swimPauseMin, wave.swimPauseMax);
        return r;
    }

    /// <summary>Slot w siatce: rzędy od góry, ostatni (niepełny) rząd wyśrodkowany.</summary>
    private Vector2 SlotOffset(Wave wave, int index, int total)
    {
        int columns = Mathf.Max(1, wave.columns);
        int rows = Mathf.CeilToInt(total / (float)columns);

        int fillRow = index / columns;   // który rząd w kolejności zapełniania
        int col = index % columns;
        int inRow = Mathf.Min(columns, total - fillRow * columns);   // niepełny jest ostatnio zapełniany rząd

        // rząd liczony od góry: przy fillFromBottom pierwszy zapełniany jest najniższy
        int rowFromTop = wave.fillFromBottom ? rows - 1 - fillRow : fillRow;

        float x = (col - (inRow - 1) / 2f) * wave.spacingX;
        float y = -rowFromTop * wave.spacingY;
        return new Vector2(x, y);
    }

    // ---------- ruch grupy ----------

    private FormationController CreateGroup(Wave wave, Vector2 center)
    {
        var root = new GameObject("Group_" + wave.waveName);
        var group = root.AddComponent<FormationController>();
        group.Setup(center, wave.sideSpeed, wave.descendSpeed);
        return group;
    }

    /// <summary>Czeka, aż grupa będzie gotowa, rusza nią na boki i (opcjonalnie) kończy po czasie.</summary>
    private IEnumerator GroupPhase(Wave wave)
    {
        if (wave.mode == WaveMode.Formation)
        {
            if (currentGroup == null) yield break;
            // ruszamy dopiero, gdy wszystkie ryby doleciały na miejsca (także po trasie wejścia)
            yield return new WaitUntil(() => currentGroup.AllInSlots());
        }
        else if (wave.mode == WaveMode.Path && wave.groupBounceOnScreen)
        {
            // czekamy, aż wszystkie ryby wpłyną na ekran
            yield return new WaitUntil(() =>
            {
                alive.RemoveAll(e => e == null);
                return alive.Count == 0 || alive.TrueForAll(IsOnScreen);
            });
            if (alive.Count == 0) yield break;

            currentGroup = GroupFromPathFish(wave);
        }
        else if (wave.mode == WaveMode.Random)
        {
            // ryby pływają same; tu tylko (opcjonalnie) kończymy falę po czasie
            if (wave.formationDuration > 0f) yield return EndRandomAfter(wave);
            yield break;
        }
        else
        {
            yield break;   // Path bez odbijania - nic do zrobienia
        }

        MoveGroup(wave, currentGroup);

        if (wave.formationDuration > 0f)
            yield return EndGroupAfter(wave, currentGroup);
    }

    /// <summary>Zatrzymuje ryby ze ścieżki w obecnym kształcie i robi z nich jedną grupę.</summary>
    private FormationController GroupFromPathFish(Wave wave)
    {
        Vector2 sum = Vector2.zero;
        foreach (var go in alive) sum += (Vector2)go.transform.position;
        Vector2 center = sum / alive.Count;

        FormationController group = CreateGroup(wave, center);
        foreach (var go in alive)
        {
            var follower = go.GetComponent<PathFollower>();
            if (follower != null) { follower.enabled = false; Destroy(follower); }

            Vector2 offset = (Vector2)go.transform.position - center;
            go.AddComponent<FormationMember>().Setup(group, offset, wave.slotFlySpeed, null, 0f);
        }
        return group;
    }

    private void MoveGroup(Wave wave, FormationController group)
    {
        float cx = group.transform.position.x;

        if (wave.bounceOffScreenEdges && cam != null && cam.orthographic)
        {
            group.GetSlotExtents(out float minX, out float maxX);
            float halfW = cam.orthographicSize * cam.aspect;
            float screenLeft = cam.transform.position.x - halfW + wave.edgeMargin;
            float screenRight = cam.transform.position.x + halfW - wave.edgeMargin;

            // granice dla ŚRODKA grupy, tak żeby skrajne ryby dotykały krawędzi
            float left = screenLeft - minX;
            float right = screenRight - maxX;
            if (left > right) left = right = cx;   // grupa szersza niż ekran - stoi w miejscu

            group.StartMoving(left, right);
            return;
        }

        if (wave.bounceOffScreenEdges)
            Debug.LogWarning("Odbijanie od krawędzi wymaga kamery ortograficznej - używam Side Range.");

        group.StartMoving(cx - wave.sideRange, cx + wave.sideRange);
    }

    private IEnumerator EndGroupAfter(Wave wave, FormationController group)
    {
        yield return new WaitForSeconds(wave.formationDuration);
        if (group == null) yield break;

        // kopia listy, bo ryby znikają w trakcie pętli
        var members = new List<FormationMember>(group.Members);
        foreach (var m in members)
        {
            if (m == null) continue;

            if (wave.formationEnd == FormationEndAction.DiveDown) m.Dive(wave.diveSpeed, despawnY);
            else m.Vanish();

            if (wave.endStagger > 0f) yield return new WaitForSeconds(wave.endStagger);
        }
    }

    private IEnumerator EndRandomAfter(Wave wave)
    {
        yield return new WaitForSeconds(wave.formationDuration);

        // kopia listy, bo ryby znikają w trakcie pętli
        var fish = new List<GameObject>(alive);
        foreach (var go in fish)
        {
            if (go == null) continue;
            var swimmer = go.GetComponent<RandomSwimmer>();
            if (swimmer == null) continue;

            if (wave.formationEnd == FormationEndAction.DiveDown) swimmer.Dive(wave.diveSpeed, despawnY);
            else swimmer.Vanish();

            if (wave.endStagger > 0f) yield return new WaitForSeconds(wave.endStagger);
        }
    }

    /// <summary>Obszar pływania w trybie Random: górna część ekranu z marginesem.</summary>
    private Rect SwimArea(Wave wave)
    {
        if (cam == null || !cam.orthographic)
        {
            // bez kamery ortograficznej: szerokość z randomSpawnHalfWidth, pas pod spawnem
            return Rect.MinMaxRect(-randomSpawnHalfWidth, spawnY - 6f, randomSpawnHalfWidth, spawnY - 1f);
        }

        Vector2 c = cam.transform.position;
        float halfH = cam.orthographicSize;
        float halfW = halfH * cam.aspect;

        float xMin = c.x - halfW + wave.swimMargin;
        float xMax = c.x + halfW - wave.swimMargin;
        float yMax = c.y + halfH - wave.swimMargin;
        float yMin = c.y + halfH - 2f * halfH * wave.swimAreaHeight + wave.swimMargin;

        if (xMin > xMax) xMin = xMax = c.x;
        if (yMin > yMax) yMin = yMax = (yMin + yMax) * 0.5f;
        return Rect.MinMaxRect(xMin, yMin, xMax, yMax);
    }

    private bool IsOnScreen(GameObject go)
    {
        if (cam == null || !cam.orthographic) return true;

        Vector3 p = go.transform.position - cam.transform.position;
        float halfH = cam.orthographicSize - onScreenInset;
        float halfW = cam.orthographicSize * cam.aspect - onScreenInset;
        return Mathf.Abs(p.x) <= halfW && Mathf.Abs(p.y) <= halfH;
    }
}