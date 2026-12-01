using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Obstacle course: puts a collectable on every square the scenario lists, picks one up when a hero
// stands on its square (after a normal move, a teleport or a swap), and shows how many are collected
// and how many remain. GameManager adds this at start-up when the scenario has collectables.
public class CollectableManager : MonoBehaviour
{
    public static CollectableManager instance;

    readonly Dictionary<Vector2Int, GameObject> remaining = new Dictionary<Vector2Int, GameObject>();
    List<PlayerManager> heroes = new List<PlayerManager>();
    int total;
    TextMeshProUGUI counter;

    public int Total => total;
    public int Collected => total - remaining.Count;
    public int Remaining => remaining.Count;
    public bool AllCollected => total > 0 && remaining.Count == 0;
    public string CounterText => counter != null ? counter.text : "";
    public event System.Action OnAllCollected;

    void Awake() => instance = this;

    public void SetUp(ScenarioConfig scenario, TileManager tiles, List<PlayerManager> players)
    {
        heroes = players.FindAll(p => p.team == Team.HERO);
        foreach (Vector2Int sq in scenario.collectables)
        {
            Space space = tiles.GetSpace(sq);
            if (space == null || remaining.ContainsKey(sq)) continue;
            remaining[sq] = MakePickup(space, remaining.Count);
        }
        total = remaining.Count;
        BuildCounter();
        UpdateCounter();
    }

    void Update()
    {
        if (remaining.Count == 0) return;
        foreach (PlayerManager hero in heroes)
        {
            if (hero == null || hero.currSpace == null) continue;
            Vector2Int sq = hero.currSpace.Square;
            if (!remaining.TryGetValue(sq, out GameObject pickup)) continue;

            remaining.Remove(sq);
            if (pickup != null) Destroy(pickup);
            GameLog.Action($"{hero.name} picked up a collectable at ({sq.x},{sq.y}). {Collected}/{total}");
            UpdateCounter();
            if (AllCollected) OnAllCollected?.Invoke();
        }
    }

    // A spinning gold coin standing on the square. Made from Unity primitives; outlined with QuickOutline.
    GameObject MakePickup(Space space, int index)
    {
        GameObject coin = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        coin.name = $"Collectable {index + 1}";
        Destroy(coin.GetComponent<Collider>());   // clicks must reach the square underneath

        Renderer tile = space.GetComponent<Renderer>();
        float top = tile != null ? tile.bounds.max.y : space.transform.position.y;
        coin.transform.position = new Vector3(space.transform.position.x, top + 0.45f, space.transform.position.z);
        coin.transform.localScale = new Vector3(0.5f, 0.04f, 0.5f);
        coin.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

        Renderer r = coin.GetComponent<Renderer>();
        r.material.color = new Color(1f, 0.8f, 0.15f);
        if (r.material.HasProperty("_EmissionColor"))
        {
            r.material.EnableKeyword("_EMISSION");
            r.material.SetColor("_EmissionColor", new Color(0.6f, 0.4f, 0.05f));
        }

        Outline outline = coin.AddComponent<Outline>();
        outline.OutlineMode = Outline.Mode.OutlineVisible;
        outline.OutlineColor = Color.white;
        outline.OutlineWidth = 4f;

        coin.AddComponent<CollectableSpin>();
        return coin;
    }

    // Top-centre counter: how many are collected and how many are left.
    void BuildCounter()
    {
        GameObject canvasGo = new GameObject("Collectables Canvas", typeof(Canvas), typeof(CanvasScaler));
        canvasGo.transform.SetParent(transform, false);
        Canvas canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;
        CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        GameObject panel = new GameObject("Counter", typeof(RectTransform), typeof(Image));
        RectTransform pr = panel.GetComponent<RectTransform>();
        pr.SetParent(canvasGo.transform, false);
        pr.anchorMin = pr.anchorMax = new Vector2(0.5f, 1f);
        pr.pivot = new Vector2(0.5f, 1f);
        pr.anchoredPosition = new Vector2(0, -20);
        pr.sizeDelta = new Vector2(620, 70);
        Image bg = panel.GetComponent<Image>();
        bg.color = new Color(0f, 0f, 0f, 0.6f);
        bg.raycastTarget = false;

        GameObject textGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        RectTransform tr = textGo.GetComponent<RectTransform>();
        tr.SetParent(pr, false);
        tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one;
        tr.offsetMin = tr.offsetMax = Vector2.zero;
        counter = textGo.GetComponent<TextMeshProUGUI>();
        counter.alignment = TextAlignmentOptions.Center;
        counter.fontSize = 34;
        counter.color = new Color(1f, 0.85f, 0.3f);
        counter.raycastTarget = false;
    }

    void UpdateCounter()
    {
        if (counter == null) return;
        counter.text = AllCollected
            ? $"All {total} collectables found!"
            : $"Collected {Collected} / {total}   -   {Remaining} remaining";
    }
}

// Spins and bobs a collectable so it reads as a pickup.
public class CollectableSpin : MonoBehaviour
{
    [SerializeField] float degreesPerSecond = 90f;
    [SerializeField] float bobHeight = 0.12f;
    [SerializeField] float bobSpeed = 2f;

    Vector3 start;
    float phase;

    void Start()
    {
        start = transform.position;
        phase = Random.value * Mathf.PI * 2f;
    }

    void Update()
    {
        transform.Rotate(Vector3.up, degreesPerSecond * Time.deltaTime, UnityEngine.Space.World);
        transform.position = start + Vector3.up * Mathf.Sin(Time.time * bobSpeed + phase) * bobHeight;
    }
}
