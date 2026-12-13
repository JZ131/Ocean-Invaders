using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public enum UpgradeType { Life, Speed, Rockets, Damage, Triple }

[System.Serializable]
public class UpgradeOffer
{
    public UpgradeType effect;
    public string title;
    public string description;
    [Min(0)] public int price;
    [Min(1)] public int requiredLevel = 1;
}

// Stan jednej rozgrywki. Restart powtarza aktualny poziom z tymi samymi zakupami.
public static class OceanRun
{
    public static string GameScene { get; private set; } = "Level1";
    public static int Completed { get; private set; }
    public static bool Finished { get; private set; }
    private static readonly HashSet<UpgradeType> owned = new HashSet<UpgradeType>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void Reset()
    {
        GameScene = "Level1";
        Completed = 0;
        Finished = false;
        owned.Clear();
    }

    public static void Complete(string nextScene)
    {
        Completed++;
        Finished = string.IsNullOrEmpty(nextScene);
        if (!Finished) GameScene = nextScene;
    }

    public static bool Has(UpgradeType effect) => owned.Contains(effect);

    public static bool Buy(UpgradeOffer item)
    {
        if (Completed == 0 || Finished || Completed < item.requiredLevel || !owned.Add(item.effect)) return false;
        if (PointsManager.Instance.TrySpend(item.price)) return true;
        owned.Remove(item.effect);
        return false;
    }

    public static void NewGame()
    {
        Reset();
        Time.timeScale = 1f;
        PointsManager.Instance.ResetPoints();
        SceneManager.LoadScene(GameScene);
    }
}

public class UpgradeManager : MonoBehaviour
{
    [SerializeField] private List<UpgradeOffer> offers;
    [SerializeField] private RectTransform template;
    [SerializeField] private GameObject table;
    [SerializeField] private Button next;
    [SerializeField] private TMP_Text heading;
    [SerializeField] private TMP_Text level;
    [SerializeField] private TMP_Text balance;

    private readonly List<Row> rows = new List<Row>();

    private class Row
    {
        public Button buy;
        public TMP_Text status;
        public GameObject check;
    }

    private void Start()
    {
        bool finished = OceanRun.Finished;
        table.SetActive(!finished);
        heading.text = finished ? "OCEAN CLEARED!" : "UPGRADES";
        level.text = OceanRun.Completed == 0 ? "Collect stars to earn points" : $"Level {OceanRun.Completed} completed";
        next.GetComponentInChildren<TMP_Text>().text = finished ? "Play Again" :
            OceanRun.Completed == 0 ? "Start Level 1" : "Next Level";

        if (!finished)
        {
            float step = 390f / Mathf.Max(5, offers.Count);
            for (int i = 0; i < offers.Count; i++)
                AddRow(offers[i], i, step);
        }
        PointsManager.PointsChanged += Refresh;
        Refresh(PointsManager.Instance.Points);
    }

    private void OnDestroy() => PointsManager.PointsChanged -= Refresh;

    private void AddRow(UpgradeOffer item, int index, float step)
    {
        var root = Instantiate(template, template.parent);
        root.name = item.title;
        root.anchoredPosition = new Vector2(0, 165f - (index + 0.5f) * step);
        float scale = Mathf.Min(1f, step / 78f);
        foreach (Transform child in root)
        {
            if (child.name == "Divider")
                ((RectTransform)child).anchoredPosition = new Vector2(0, -step / 2f);
            else child.localScale = Vector3.one * scale;
        }

        bool locked = OceanRun.Completed < item.requiredLevel || OceanRun.Completed == 0;
        var ink = locked ? new Color32(170, 182, 192, 255) : new Color32(212, 255, 245, 255);
        void SetCell(string cell, string text)
        {
            var label = root.Find(cell).GetComponent<TMP_Text>();
            label.text = text;
            label.color = ink;
        }
        SetCell("Upgrade", item.title);
        SetCell("Effect", item.description);
        SetCell("Cost", item.price.ToString());

        var row = new Row
        {
            buy = root.Find("Buy").GetComponent<Button>(),
            status = root.Find("Status").GetComponent<TMP_Text>(),
            check = root.Find("Check").gameObject
        };
        row.buy.onClick.AddListener(() => OceanRun.Buy(item));
        rows.Add(row);
        root.gameObject.SetActive(true);
    }

    private void Refresh(int points)
    {
        balance.text = $"{points} points";
        for (int i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            var item = offers[i];
            bool owned = OceanRun.Has(item.effect);
            bool locked = !owned && (OceanRun.Completed == 0 || OceanRun.Completed < item.requiredLevel);
            bool canBuy = !owned && !locked && points >= item.price;
            row.buy.gameObject.SetActive(canBuy);
            row.check.SetActive(owned);
            var position = row.status.rectTransform.anchoredPosition;
            position.x = locked ? row.buy.GetComponent<RectTransform>().anchoredPosition.x : 389f;
            row.status.rectTransform.anchoredPosition = position;
            row.status.gameObject.SetActive(!canBuy);
            row.status.text = owned ? "<color=#55EBE6>OWNED</color>" :
                locked ? $"LOCKED\n<size=75%>After level {item.requiredLevel}</size>" :
                "<size=79%>NOT ENOUGH\nPOINTS</size>";
        }
    }

    public void ContinueGame()
    {
        if (OceanRun.Finished) OceanRun.NewGame();
        else SceneManager.LoadScene(OceanRun.GameScene);
    }

    public void Menu() => SceneManager.LoadScene("MainMenu");
}
