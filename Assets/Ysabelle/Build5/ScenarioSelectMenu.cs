using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Build 5: the start-up screen that lists every scenario asset and starts GamePlay with the chosen one.
// The whole screen is built in code from the assets in Resources/Scenarios, so adding a sixth scenario
// is a new asset and nothing else. Put this on one empty GameObject in the ScenarioSelect scene.
public class ScenarioSelectMenu : MonoBehaviour
{
    [SerializeField] string gameSceneName = ScenarioSession.GameSceneName;
    [Tooltip("Scene the Back button returns to. Empty = no Back button.")]
    [SerializeField] string backSceneName = "Start Screen";

    [Header("Colours")]
    [SerializeField] Color background = new Color(0.10f, 0.12f, 0.16f);
    [SerializeField] Color panel = new Color(0.16f, 0.19f, 0.25f);
    [SerializeField] Color button = new Color(0.24f, 0.29f, 0.38f);
    [SerializeField] Color selected = new Color(0.86f, 0.62f, 0.20f);
    [SerializeField] Color text = new Color(0.95f, 0.95f, 0.95f);

    readonly List<Image> listButtons = new List<Image>();
    List<ScenarioConfig> scenarios;
    ScenarioConfig current;

    TextMeshProUGUI titleText, detailText;
    RectTransform mapRoot;
    Button playButton;

    void Start()
    {
        scenarios = ScenarioSession.All();
        BuildUI();
        if (scenarios.Count > 0) Select(ScenarioSession.Selected != null && scenarios.Contains(ScenarioSession.Selected)
            ? ScenarioSession.Selected : scenarios[0]);
        else detailText.text = "No scenarios found in Resources/Scenarios.";
    }

    // ---------------- Actions ----------------

    public void Select(ScenarioConfig scenario)
    {
        current = scenario;
        for (int i = 0; i < scenarios.Count; i++)
            listButtons[i].color = scenarios[i] == scenario ? selected : button;

        titleText.text = scenario.displayName;
        detailText.text = Describe(scenario);
        DrawMap(scenario);
        playButton.interactable = true;
    }

    public void Play()
    {
        if (current == null) return;
        ScenarioSession.Selected = current;
        SceneManager.LoadScene(gameSceneName);
    }

    public void Back()
    {
        if (!string.IsNullOrEmpty(backSceneName)) SceneManager.LoadScene(backSceneName);
    }

    // Selects scenario i and loads it (used by the editor smoke run).
    public void PlayIndex(int i)
    {
        Select(scenarios[i]);
        Play();
    }

    static string Describe(ScenarioConfig s)
    {
        StringBuilder sb = new StringBuilder();
        sb.AppendLine($"<i>\"{s.fourWords}\"</i>   {s.experience} - lead dial: {s.leadDial}");
        sb.AppendLine();
        sb.AppendLine(s.description);
        sb.AppendLine();
        sb.AppendLine($"<b>Players</b>  {s.playerCount} (four heroes and the Villain)");
        if (s.ruleSheetSetup) sb.AppendLine("<b>Board</b>  empty; 1d6 environment pieces are drawn and placed at setup (rule sheet step 2)");
        else sb.AppendLine($"<b>Board</b>  {s.tiles.Count} tiles, {s.OpenSquareCount()} of {(s.board != null ? s.board.SpaceCount : 0)} squares open");
        sb.AppendLine($"<b>Victory</b>  {s.VictoryText()}");
        sb.AppendLine($"<b>Time limit</b>  {s.RoundLimitText()}");
        sb.AppendLine($"<b>Minion figures</b>  {(s.minionFiguresAvailable > 0 ? s.minionFiguresAvailable.ToString() : "no figure limit")}");
        if (s.removedCards.Count > 0) sb.AppendLine($"<b>Removed cards</b>  {string.Join(", ", s.removedCards)}");
        sb.AppendLine();
        sb.AppendLine("<b>Starts</b>");
        foreach (CharacterStart c in s.starts)
            sb.AppendLine(s.ruleSheetSetup ? $"  {c.role}: any square in its start zone (rule sheet step 3), keeps {c.Keep(c.role == CharacterRole.Villain)} of {c.Draw(c.role == CharacterRole.Villain)}"
                : $"  {c.role}: pad {c.padLabel} ({c.square.x},{c.square.y}), keeps {c.Keep(c.role == CharacterRole.Villain)} of {c.Draw(c.role == CharacterRole.Villain)}");
        return sb.ToString();
    }

    // ---------------- Layout (all in code) ----------------

    void BuildUI()
    {
        if (FindAnyObjectByType<EventSystem>() == null)
        {
            GameObject es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            es.transform.SetParent(transform, false);
        }

        GameObject canvasGo = new GameObject("Scenario Select Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.transform.SetParent(transform, false);
        Canvas canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        RectTransform root = (RectTransform)canvasGo.transform;

        Panel(root, "Background", background, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        Label(root, "Heading", "Choose a Scenario", 56, FontStyles.Bold, TextAlignmentOptions.Left,
              new Vector2(0, 1), new Vector2(1, 1), new Vector2(60, -110), new Vector2(-60, -30));

        // Left: one button per scenario, in teaching order
        RectTransform list = Panel(root, "List", panel, new Vector2(0, 0), new Vector2(0.3f, 1),
                                   new Vector2(60, 140), new Vector2(-20, -130));
        for (int i = 0; i < scenarios.Count; i++)
        {
            ScenarioConfig s = scenarios[i];
            float top = -20 - i * 110;
            Button b = MakeButton(list, $"{s.teachingOrder}. {s.displayName}\n<size=22>{s.experience} - {s.RoundLimitText()}</size>", 30,
                                  new Vector2(0, 1), new Vector2(1, 1), new Vector2(20, top - 95), new Vector2(-20, top));
            b.onClick.AddListener(() => Select(s));
            listButtons.Add(b.GetComponent<Image>());
        }

        // Right: details and a small map of the setup
        RectTransform details = Panel(root, "Details", panel, new Vector2(0.3f, 0), new Vector2(1, 1),
                                      new Vector2(20, 140), new Vector2(-60, -130));
        titleText = Label(details, "Title", "", 44, FontStyles.Bold, TextAlignmentOptions.TopLeft,
                          new Vector2(0, 1), new Vector2(0.62f, 1), new Vector2(30, -90), new Vector2(0, -20));
        detailText = Label(details, "Text", "", 26, FontStyles.Normal, TextAlignmentOptions.TopLeft,
                           new Vector2(0, 0), new Vector2(0.62f, 1), new Vector2(30, 20), new Vector2(0, -100));

        mapRoot = new GameObject("Map", typeof(RectTransform)).GetComponent<RectTransform>();
        mapRoot.SetParent(details, false);
        mapRoot.anchorMin = new Vector2(0.64f, 0.05f);
        mapRoot.anchorMax = new Vector2(0.98f, 0.95f);
        mapRoot.offsetMin = mapRoot.offsetMax = Vector2.zero;

        // Bottom buttons
        playButton = MakeButton(root, "Play", 40, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-380, 30), new Vector2(-60, 115));
        playButton.onClick.AddListener(Play);
        playButton.GetComponent<Image>().color = selected;
        playButton.interactable = false;

        if (!string.IsNullOrEmpty(backSceneName))
        {
            Button back = MakeButton(root, "Back", 36, new Vector2(0, 0), new Vector2(0, 0), new Vector2(60, 30), new Vector2(320, 115));
            back.onClick.AddListener(Back);
        }
    }

    // The papermap: one cell per square, coloured by tile, with the start squares lettered. Row 0 (heroes) at the bottom.
    void DrawMap(ScenarioConfig s)
    {
        foreach (Transform child in mapRoot) Destroy(child.gameObject);
        if (s.board == null) return;

        int cols = s.board.columns, rows = s.board.rows;
        Dictionary<Vector2Int, string> labels = new Dictionary<Vector2Int, string>();
        foreach (CharacterStart c in s.starts)
            labels[c.square] = c.role == CharacterRole.Villain ? "V" : c.role.ToString().Substring(0, 1);

        for (int x = 0; x < cols; x++)
        {
            for (int y = 0; y < rows; y++)
            {
                Vector2Int sq = new Vector2Int(x, y);
                TerrainType t = s.TileAt(sq);
                Color c = t == TerrainType.Open
                    ? (s.board.InStartZone(sq) ? new Color(0.55f, 0.7f, 0.55f) : new Color(0.35f, 0.6f, 0.3f))
                    : s.board.ColorFor(t);
                if (sq == s.chokepoint) c = Color.Lerp(c, Color.yellow, 0.35f);

                RectTransform cell = Panel(mapRoot, $"{x},{y}", c,
                    new Vector2((float)x / cols, (float)y / rows), new Vector2((float)(x + 1) / cols, (float)(y + 1) / rows),
                    new Vector2(1, 1), new Vector2(-1, -1));
                if (labels.TryGetValue(sq, out string l))
                    Label(cell, "Start", l, 20, FontStyles.Bold, TextAlignmentOptions.Center, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            }
        }
    }

    RectTransform Panel(RectTransform parent, string name, Color color, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = aMin; rt.anchorMax = aMax; rt.offsetMin = oMin; rt.offsetMax = oMax;
        go.GetComponent<Image>().color = color;
        return rt;
    }

    TextMeshProUGUI Label(RectTransform parent, string name, string value, float size, FontStyles style,
                          TextAlignmentOptions align, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = aMin; rt.anchorMax = aMax; rt.offsetMin = oMin; rt.offsetMax = oMax;
        TextMeshProUGUI t = go.GetComponent<TextMeshProUGUI>();
        t.text = value; t.fontSize = size; t.fontStyle = style; t.alignment = align; t.color = text;
        t.richText = true; t.raycastTarget = false;
        return t;
    }

    Button MakeButton(RectTransform parent, string label, float size, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax)
    {
        RectTransform rt = Panel(parent, label.Split('\n')[0], button, aMin, aMax, oMin, oMax);
        Button b = rt.gameObject.AddComponent<Button>();
        b.targetGraphic = rt.GetComponent<Image>();
        Label(rt, "Label", label, size, FontStyles.Bold, TextAlignmentOptions.Center, Vector2.zero, Vector2.one, new Vector2(10, 5), new Vector2(-10, -5));
        return b;
    }
}
