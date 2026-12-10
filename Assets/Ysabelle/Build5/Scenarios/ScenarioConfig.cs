using System.Collections.Generic;
using UnityEngine;

// Build 5: one scenario = one asset. Everything that differs between the five scenarios on the
// team's Index Cards Padlet (GDD v5.0 Part 5) is a field here. GameManager reads the chosen asset
// at start-up; nothing scenario-specific lives in a scene or a script.
//
// Create a new one with Assets > Create > Convergence > Scenario. Put it in
// Assets/Ysabelle/Build5/Resources/Scenarios/ and it shows up on the Scenario Select screen.
[CreateAssetMenu(menuName = "Convergence/Scenario", fileName = "NewScenario")]
public class ScenarioConfig : ScriptableObject
{
    [Header("Identity (as the table named it)")]
    public string displayName = "New Scenario";
    [TextArea(2, 5)] public string description;
    [Tooltip("The experience goal drawn from the cup (Tense, Cruel, Frantic, Cerebral, Sprawling).")]
    public string experience;
    [Tooltip("The dial that leads this scenario.")]
    public string leadDial;
    [Tooltip("The four-word pitch on the setup card.")]
    public string fourWords;
    [Tooltip("Position in the teaching order (GDD 5.4). The select screen lists scenarios in this order.")]
    public int teachingOrder = 1;
    [Tooltip("Rank from the Week 6 ranking (GDD 5.3), 1 = best.")]
    public int rank = 1;

    [Header("Players")]
    [Tooltip("Figures at the table: four heroes plus the Villain.")]
    public int playerCount;

    [Header("Setup (Build 9)")]
    [Tooltip("On: the board and the figures are set up by the rule sheet's procedure (roll for pieces, draw environment " +
             "cards, place figures in the start zones), and the tiles and start squares below are ignored. " +
             "Off: this scenario's setup card fixes the pieces and the start squares, and those steps lay them out as listed.")]
    public bool ruleSheetSetup;

    [Header("Board (map-shape dial)")]
    [Tooltip("The physical board this scenario is laid out on (the repaired foam board).")]
    public BoardDefinition board;
    [Tooltip("Tiles placed before turn one. Every square not listed is open ground.")]
    public List<TilePlacement> tiles = new List<TilePlacement>();
    [Tooltip("The chokepoint named on the setup card, for the label on the board. (-1,-1) = none.")]
    public Vector2Int chokepoint = new Vector2Int(-1, -1);

    [Header("Starting positions and hands (starting-position and component-budget dials)")]
    public List<CharacterStart> starts = new List<CharacterStart>();
    [Tooltip("Squares where minions stand at the start. Empty = the Villain starts with no minions on the board.")]
    public List<Vector2Int> startingMinions = new List<Vector2Int>();
    [Tooltip("Squares holding a collectable. A hero that ends a move on one picks it up. Empty = no collectables.")]
    public List<Vector2Int> collectables = new List<Vector2Int>();

    [Header("Cards in play (component-budget dial)")]
    [Tooltip("Cards the Villain always starts with in hand (Summon, Must Have).")]
    public List<string> villainMustHave = new List<string> { "Summon" };
    [Tooltip("Cards taken out of every deck before setup (e.g. Steal in Open Field). Matched by card name.")]
    public List<string> removedCards = new List<string>();
    [Tooltip("Minion figures in the box for this scenario. The cap is the lower of this and the minion limit on the BalanceConfig asset. 0 = no figure limit.")]
    public int minionFiguresAvailable;
    // Build 8: hand limit, points per round and cards per round were here, one copy in every scenario asset
    // (7 copies of each). The table treats them as one value each, so they moved to the BalanceConfig asset.

    [Header("Victory and time limit")]
    public VictoryCondition victoryCondition = VictoryCondition.Standard;
    [Tooltip("Rounds the heroes have before the Villain wins. 0 = no limit (free play).")]
    public int roundLimit = 0;

    public CharacterStart StartFor(CharacterRole role) => starts.Find(s => s.role == role);

    public bool IsRemoved(string cardName) => removedCards.Exists(n => CardNames.Same(n, cardName));

    // Count of squares a figure can stand on (bridges are open ground).
    public int OpenSquareCount()
    {
        if (board == null) return 0;
        int blocked = 0;
        foreach (TilePlacement t in tiles)
            if (TerrainRules.BlocksMovement(t.type)) blocked++;
        return board.columns * board.rows - blocked;
    }

    public string VictoryText()
    {
        switch (victoryCondition)
        {
            case VictoryCondition.NoHeroDowned: return "Villain to 0 HP with no hero downed";
            case VictoryCondition.CollectAll: return $"Collect all {collectables.Count} collectables";
            default: return "Villain to 0 HP";
        }
    }

    public string RoundLimitText() => roundLimit > 0 ? $"{roundLimit} rounds" : "No limit";

    // Catches typos in the asset before the scene tries to load it. Returns a list of problems (empty = fine).
    public List<string> Validate()
    {
        List<string> problems = new List<string>();
        if (board == null) { problems.Add("No board assigned."); return problems; }

        HashSet<Vector2Int> tileSquares = new HashSet<Vector2Int>();
        foreach (TilePlacement t in tiles)
        {
            if (!board.InBounds(t.square)) problems.Add($"Tile {t.type} at {t.square} is off the board.");
            if (!tileSquares.Add(t.square)) problems.Add($"Two tiles on {t.square}.");
        }

        HashSet<Vector2Int> taken = new HashSet<Vector2Int>();
        foreach (CharacterStart s in starts)
        {
            if (ruleSheetSetup) continue;   // Build 9: squares are chosen by setup step 3.2, not listed
            if (!board.InBounds(s.square)) problems.Add($"{s.role} starts off the board at {s.square}.");
            if (tileSquares.Contains(s.square) && TerrainRules.BlocksMovement(TileAt(s.square)))
                problems.Add($"{s.role} starts on a blocked tile at {s.square}.");
            if (!taken.Add(s.square)) problems.Add($"Two figures start on {s.square}.");
        }
        foreach (Vector2Int m in startingMinions)
            if (!taken.Add(m)) problems.Add($"Starting minion on an occupied square {m}.");

        HashSet<Vector2Int> coins = new HashSet<Vector2Int>();
        foreach (Vector2Int c in collectables)
        {
            if (!board.InBounds(c)) problems.Add($"Collectable at {c} is off the board.");
            else if (TerrainRules.BlocksMovement(TileAt(c))) problems.Add($"Collectable at {c} is on a blocked tile.");
            if (!coins.Add(c)) problems.Add($"Two collectables on {c}.");
        }
        if (victoryCondition == VictoryCondition.CollectAll && collectables.Count == 0)
            problems.Add("Victory is Collect All but there are no collectables.");

        if (starts.Count != playerCount) problems.Add($"Player count is {playerCount} but {starts.Count} starts are listed.");
        return problems;
    }

    public TerrainType TileAt(Vector2Int square)
    {
        foreach (TilePlacement t in tiles)
            if (t.square == square) return t.type;
        return TerrainType.Open;
    }
}

// Card names on the table and in the prefabs differ in spacing/case ("RoundHouse Kick"), so compare loosely.
public static class CardNames
{
    public static string Key(string s) => string.IsNullOrEmpty(s) ? "" : s.Replace(" ", "").ToLowerInvariant();
    public static bool Same(string a, string b) => Key(a) == Key(b);
}
