using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

// Build 9 evidence: the cold start, end to end, with nobody touching the scene.
//   Start Screen  ->  Scenario Select (the same LoadScene the Start Screen's button calls)
//   -> pick a scenario with ScenarioSelectMenu.Select + Play (the same calls its buttons make)
//   -> GamePlay runs SetupProcedure -> the first player's turn is open.
// Then it checks the starting position against the rule sheet: every setup step ran in order, the board is laid out,
// pieces match the d6 and stay out of the start zones with a path open, hands are dealt, figures stand in the right
// start zones, HP and points are at the card maximum, and the first player is the one who rolled highest.
// Writes Build9_ColdStart.txt in the project folder, with the full starting position of the seeded run for the
// parity check (Docs/Build9/ParityCheck.md).
//
// Start it from the editor menu: Convergence > Build 9 > Run Cold Start Check.
public class ColdStartRunner : MonoBehaviour
{
    const string RequestKey = "Build9.ColdStart.Requested";
    const string QuitKey = "Build9.ColdStart.Quit";
    public const int ParitySeed = 410;   // not balance: the seed the parity check copies to the table

#if UNITY_EDITOR
    public static bool Requested
    {
        get => UnityEditor.SessionState.GetBool(RequestKey, false);
        set => UnityEditor.SessionState.SetBool(RequestKey, value);
    }
    public static bool QuitEditorWhenDone
    {
        get => UnityEditor.SessionState.GetBool(QuitKey, false);
        set => UnityEditor.SessionState.SetBool(QuitKey, value);
    }
#else
    public static bool Requested { get => false; set { } }
    public static bool QuitEditorWhenDone { get => false; set { } }
#endif

    static readonly string[] StepOrder = { "0", "1.1", "1.2", "1.3", "2.1", "2.2", "2.3", "2.4", "2.5", "3.1", "3.2", "3.3", "4" };

    readonly StringBuilder report = new StringBuilder();
    string parityPosition = "";
    int failures;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (!Requested) return;
        Requested = false;
        GameObject go = new GameObject("Cold Start Runner");
        DontDestroyOnLoad(go);
        go.AddComponent<ColdStartRunner>();
    }

    IEnumerator Start()
    {
        bool quit = QuitEditorWhenDone;
        QuitEditorWhenDone = false;
        Line($"Build 9 cold start check - {System.DateTime.Now:yyyy-MM-dd HH:mm}");
        Line("Path for every run: Start Screen -> Scenario Select -> pick the scenario -> Play -> first turn. No scene editing.");
        Line("");

        List<ScenarioConfig> all = ScenarioSession.All();
        ScenarioConfig full = all.Find(s => s.ruleSheetSetup);
        if (full != null)
        {
            yield return RunOne(full, ParitySeed, true);
            yield return RunOne(full, 1, false);
            yield return RunOne(full, 2, false);
            yield return RunOne(full, 3, false);
        }
        else Check(false, "a scenario with ruleSheetSetup is on the select screen");
        foreach (ScenarioConfig s in all)
            if (!s.ruleSheetSetup) yield return RunOne(s, 0, false);

        Line(failures == 0 ? "ALL COLD STARTS REACHED A FIRST TURN" : $"{failures} CHECK(S) FAILED");
        Line("");
        Line("==================== Starting position for the parity check (seed " + ParitySeed + ") ====================");
        Line(parityPosition);
        string text = report.ToString();
        Debug.Log(text);
        try { File.WriteAllText(Path.Combine(Application.dataPath, "..", "Build9_ColdStart.txt"), text); }
        catch (System.Exception e) { Debug.LogWarning("Could not write Build9_ColdStart.txt: " + e.Message); }

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
        if (quit) UnityEditor.EditorApplication.Exit(failures == 0 ? 0 : 1);
#endif
        Destroy(gameObject);
    }

    IEnumerator RunOne(ScenarioConfig s, int seed, bool keepPosition)
    {
        Line($"== {s.displayName}" + (seed != 0 ? $", seed {seed}" : ", unseeded") + " ==");
        ScenarioSession.Selected = null;

        // 1. Launch: the first scene in the build.
        SceneManager.LoadScene("Start Screen");
        yield return null;
        yield return null;
        Check(SceneManager.GetActiveScene().name == "Start Screen", "launch opens the Start Screen");

        // 2. The Start Screen's button: ChangeScenes.LoadScene("ScenarioSelect").
        SceneManager.LoadScene(ScenarioSession.SelectSceneName);
        yield return null;
        yield return null;
        ScenarioSelectMenu menu = FindAnyObjectByType<ScenarioSelectMenu>();
        if (!Check(menu != null, "Scenario Select screen is up")) { Line(""); yield break; }

        // 3. Click the scenario, then Play.
        pendingSeed = seed;
        SceneManager.sceneLoaded += ApplySeed;
        menu.Select(s);
        menu.Play();

        GameManager gm = null;
        float timeout = Time.realtimeSinceStartup + 60f;
        while ((gm == null || !gm.GameReady || gm.CurrentPlayer == null || !gm.CurrentPlayer.IsTurn) && Time.realtimeSinceStartup < timeout)
        {
            gm = FindAnyObjectByType<GameManager>();
            yield return null;
        }
        SceneManager.sceneLoaded -= ApplySeed;
        if (!Check(gm != null && gm.GameReady && gm.CurrentPlayer != null && gm.CurrentPlayer.IsTurn,
                   "GamePlay reached the first player's turn")) { Line(""); yield break; }
        Check(gm.Scenario == s, $"running '{gm.Scenario.displayName}'");

        SetupProcedure setup = gm.Setup;
        TileManager tm = TileManager.instance;
        BoardDefinition board = tm.Board;
        BalanceConfig b = BalanceConfig.Current;

        // Every step, once, in the rule sheet's order
        List<string> ran = setup.StepsDone.ConvertAll(x => x.Substring(5, x.IndexOf(". ", 5) - 5));   // "Step 1.1. Title" -> "1.1"
        Check(string.Join(",", ran) == string.Join(",", StepOrder), $"setup steps ran in order: {string.Join(" ", ran)}");

        // Board
        Check(tm.Columns * tm.Rows == board.SpaceCount, $"board laid out: {tm.Columns} x {tm.Rows}");
        int piecesInStartZone = 0, pieceSquares = 0;
        for (int c = 0; c < tm.Columns; c++)
            for (int r = 0; r < tm.Rows; r++)
            {
                Space sp = tm.GetSpace(new Vector2Int(c, r));
                if (sp.Terrain == TerrainType.Open) continue;
                pieceSquares++;
                if (board.InStartZone(sp.Square) && s.ruleSheetSetup) piecesInStartZone++;
            }
        if (s.ruleSheetSetup)
        {
            int counted = setup.Placements.FindAll(p => p.type != TerrainType.Bridge).Count;
            Check(setup.PiecesRolled >= 1 && setup.PiecesRolled <= b.environmentPieceDie,
                  $"1d{b.environmentPieceDie} rolled {setup.PiecesRolled}");
            Check(counted == setup.PiecesRolled, $"{counted} piece(s) placed for the roll of {setup.PiecesRolled} " +
                  $"(+{setup.Placements.Count - counted} bridge(s)): " +
                  string.Join(", ", setup.Placements.ConvertAll(p => $"{p.type} by {p.by}")));
            Check(piecesInStartZone == 0, "no piece in a start zone");
            GameBox box = GameBox.Current;
            bool withinBox = true;
            foreach (GameBox.PieceStock st in box.pieces)
                if (setup.Placements.FindAll(p => p.type == st.terrain).Count > st.count) withinBox = false;
            Check(withinBox, "no more of any piece than the box holds");
        }
        else Check(pieceSquares == s.tiles.Count, $"{pieceSquares} tile squares from the setup card ({s.tiles.Count} listed)");
        Check(tm.StartZonesConnected(), "a path of open squares joins the two start zones");

        // Figures, trackers, hands
        foreach (PlayerManager p in gm.players)
        {
            CharacterStart st = s.StartFor(p.Role);
            bool villain = p.Role == CharacterRole.Villain;
            Vector2Int at = p.currSpace != null ? p.currSpace.Square : new Vector2Int(-1, -1);
            bool placeOk = s.ruleSheetSetup
                ? (villain ? at.y >= board.rows - board.startZoneRows : at.y < board.startZoneRows) && board.InBounds(at)
                : at == st.square;
            int hand = p.Inventory.cards.Count, deck = p.Inventory.deck.Count;
            int expectedHand = st.Keep(villain) + (villain ? s.villainMustHave.Count : 0);
            int deckSize = b.For(p.Role).deckSize - (s.removedCards.Count > 0 ? CountRemoved(p, s) : 0);
            BalanceConfig.CharacterNumbers card = b.For(p.Role);
            bool trackersOk = st.startingHp >= 0 || (p.playerData.hitPoints == card.hp && p.playerData.maxHitPoints == card.hp);
            trackersOk &= st.startingPoints >= 0 || p.playerData.actionPoints == card.maxPoints;
            Check(placeOk && hand == expectedHand && trackersOk,
                  $"{p.name,-16} at ({at.x},{at.y}){(s.ruleSheetSetup ? (villain ? " Villain zone" : " hero zone") : $" pad {st.padLabel}")}; " +
                  $"HP {p.playerData.hitPoints}/{card.hp}, pts {p.playerData.actionPoints}/{card.maxPoints}; " +
                  $"hand {hand} (rule: {expectedHand}), deck {deck}, hand + deck {hand + deck} of {deckSize}");
        }

        // First player
        if (s.leadDial == "Playtest reproduction")
            Line("   playtest reproduction: turn order kept as written");
        else
        {
            int top = int.MinValue;
            foreach (int r in setup.TurnOrderRolls.Values) top = Mathf.Max(top, r);
            Check(setup.FirstPlayer == gm.CurrentPlayer && setup.TurnOrderRolls[setup.FirstPlayer] == top,
                  $"first player {gm.CurrentPlayer.name} rolled the highest d20 ({top}); order {string.Join(" -> ", gm.players.ConvertAll(p => p.name))}");
            GameBox box = GameBox.Current;
            bool clockwise = true;
            for (int i = 1; i < gm.players.Count; i++)
            {
                int prev = box.SeatOf(gm.players[i - 1].Role), now = box.SeatOf(gm.players[i].Role);
                if (now != prev + 1 && !(prev == LastSeat(gm, box) && now == FirstSeat(gm, box))) clockwise = false;
            }
            Check(clockwise, "play goes clockwise around the seats from the first player");
        }

        if (keepPosition) parityPosition = setup.StartingPosition;
        Line("");
        yield return null;
    }

    static int FirstSeat(GameManager gm, GameBox box) { int m = int.MaxValue; foreach (var p in gm.players) m = Mathf.Min(m, box.SeatOf(p.Role)); return m; }
    static int LastSeat(GameManager gm, GameBox box) { int m = int.MinValue; foreach (var p in gm.players) m = Mathf.Max(m, box.SeatOf(p.Role)); return m; }

    static int CountRemoved(PlayerManager p, ScenarioConfig s)
    {
        int n = 0;
        foreach (string name in s.removedCards)
            foreach (var c in Convergence.Rules.CardCatalog.DeckFor(GameManager.ToRulesRole(p.Role)))
                if (CardNames.Same(name, c.name)) n++;
        return n;
    }

    int pendingSeed;

    // GamePlay's GameManager reads its seed in Start, so set it the moment the scene loads.
    void ApplySeed(Scene scene, LoadSceneMode mode)
    {
        GameManager gm = FindAnyObjectByType<GameManager>();
        if (gm == null) return;
        gm.SetupSeed = pendingSeed;
        gm.SetupStepPause = 0f;
    }

    bool Check(bool ok, string what)
    {
        if (!ok) failures++;
        Line($"  [{(ok ? "PASS" : "FAIL")}] {what}");
        return ok;
    }

    void Line(string s) => report.AppendLine(s);
}
