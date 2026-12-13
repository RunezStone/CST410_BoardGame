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

    // Sprint 3: every colour and text size comes from Palette.asset, through HudKit.
    readonly List<Button> listButtons = new List<Button>();
    List<ScenarioConfig> scenarios;
    ScenarioConfig current;

    TextMeshProUGUI titleText, detailText;
    RectTransform mapRoot;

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
        {
            PaletteRole fill = scenarios[i] == scenario ? PaletteRole.Dominant : PaletteRole.Paper;
            listButtons[i].transform.Find("Fill").GetComponent<Image>().color = Palette.Current[fill].color;
            listButtons[i].GetComponentInChildren<TMP_Text>().color = Palette.TextOn(fill);
        }

        titleText.text = scenario.displayName;
        detailText.text = Describe(scenario);
        DrawMap(scenario);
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

    const float MapCell = 48;

    void BuildUI()
    {
        if (FindAnyObjectByType<EventSystem>() == null)
        {
            GameObject es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            es.transform.SetParent(transform, false);
        }

        var canvasGo = new GameObject("Scenario Select Canvas", typeof(RectTransform));
        canvasGo.transform.SetParent(transform, false);
        UIKit.OverlayCanvas(canvasGo, 0);
        Transform root = canvasGo.transform;
        UIKit.Image(UIKit.Fill(root, "Background"), Palette.Paper);
        HudKit.Text(root, "Heading", "Choose a scenario", 60, 36, 900, 70, HudKit.Title, bold: true);

        // Left: one button per scenario, in teaching order
        for (int i = 0; i < scenarios.Count; i++)
        {
            ScenarioConfig s = scenarios[i];
            Button b = HudKit.Button(root, $"{s.teachingOrder}. {s.displayName}\n<size={HudKit.Small}>{s.experience} - {s.RoundLimitText()}</size>",
                                     null, 60, 130 + i * 101, 520, 93, PaletteRole.Paper, () => Select(s));
            b.name = s.displayName;
            listButtons.Add(b);
        }

        // Right: details and a small map of the setup
        RectTransform details = HudKit.Box(root, "Details", 610, 130, 1250, 800, PaletteRole.Paper);
        titleText = HudKit.Text(details, "Title", "", 30, 16, 660, 60, HudKit.Title, bold: true);
        detailText = HudKit.Text(details, "Text", "", 30, 90, 660, 690, HudKit.Small, align: TextAlignmentOptions.TopLeft, wrap: true);
        mapRoot = UIKit.Rect(details, "Map", 722, 36, 500, 740);

        HudKit.Button(root, "Play", null, 1540, 958, 320, 78, PaletteRole.Dominant, Play);
        if (!string.IsNullOrEmpty(backSceneName)) HudKit.Button(root, "Back", null, 60, 958, 260, 78, PaletteRole.Paper, Back);
    }

    // The papermap, in the same colours as the board (BoardLook), with the start squares lettered.
    // Row 0 (heroes) is at the bottom; the accent frame is the scenario's chokepoint.
    void DrawMap(ScenarioConfig s)
    {
        foreach (Transform child in mapRoot) Destroy(child.gameObject);
        if (s.board == null) return;

        int cols = s.board.columns, rows = s.board.rows;
        UIKit.Image(UIKit.Rect(mapRoot, "Lines", 0, 0, cols * MapCell + 2, rows * MapCell + 2), Palette.Ink);
        for (int x = 0; x < cols; x++)
            for (int y = 0; y < rows; y++)
            {
                var sq = new Vector2Int(x, y);
                TerrainType t = s.TileAt(sq);
                float px = x * MapCell, py = (rows - 1 - y) * MapCell;
                bool choke = sq == s.chokepoint;
                if (choke) Fill(px + 2, py + 2, MapCell - 2, PaletteRole.Accent);
                Fill(px + (choke ? 7 : 2), py + (choke ? 7 : 2), MapCell - (choke ? 12 : 2), BoardLook.Tile(t));
                if (t != TerrainType.Open && t != TerrainType.River) Fill(px + 12, py + 12, MapCell - 22, BoardLook.Piece(t));
            }
        foreach (CharacterStart c in s.starts)
        {
            PaletteRole side = Palette.Side(c.role == CharacterRole.Villain);
            float px = c.square.x * MapCell, py = (rows - 1 - c.square.y) * MapCell;
            Fill(px + 6, py + 6, MapCell - 10, side);
            HudKit.Text(mapRoot, "Start", c.role.ToString().Substring(0, 1), px, py, MapCell, MapCell, HudKit.Body, Palette.TextRoleOn(side), true, TextAlignmentOptions.Center);
        }

        void Fill(float px, float py, float size, PaletteRole role) =>
            UIKit.Image(UIKit.Rect(mapRoot, role.ToString(), px, py, size, size), Palette.Current[role].color);
    }
}
