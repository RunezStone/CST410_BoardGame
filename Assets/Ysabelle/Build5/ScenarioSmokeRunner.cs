using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

// Build 5 evidence: loads GamePlay once per scenario and checks that the scenario loads, the board renders
// with the right squares and links, every figure stands where the setup card says, and the turn loop runs:
// it presses End Turn for a full round plus one turn, so it sees the turn pass, the round advance, and the
// end-of-round refill. Results go to the Console and to Build5_SmokeRun.txt in the project folder.
//
// Start it from the editor menu: Convergence > Build 5 > Smoke Run All Scenarios.
public class ScenarioSmokeRunner : MonoBehaviour
{
    // Stored in the editor's SessionState because entering Play mode reloads scripts and clears statics.
    const string RequestKey = "Build5.SmokeRun.Requested";
    const string QuitKey = "Build5.SmokeRun.Quit";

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

    readonly StringBuilder report = new StringBuilder();
    int failures;
    bool quitWhenDone;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (!Requested) return;
        Requested = false;
        GameObject go = new GameObject("Scenario Smoke Runner");
        DontDestroyOnLoad(go);
        go.AddComponent<ScenarioSmokeRunner>();
    }

    IEnumerator Start()
    {
        quitWhenDone = QuitEditorWhenDone;
        QuitEditorWhenDone = false;
        // Build 7: the playtest reproductions (lead dial "Playtest reproduction") start mid-situation on purpose,
        // so they are not part of the Build 5 setup smoke run.
        // Build 9: a rule-sheet-setup scenario rolls its pieces, so it has no fixed tiles to check; the Build 9 cold start check covers it.
        List<ScenarioConfig> all = ScenarioSession.All().FindAll(s => s.leadDial != "Playtest reproduction" && !s.ruleSheetSetup);
        Line($"Build 5 smoke run - {System.DateTime.Now:yyyy-MM-dd HH:mm} - {all.Count} scenarios");
        Line("");

        foreach (ScenarioConfig s in all)
            yield return RunOne(s);

        Line(failures == 0 ? "ALL SCENARIOS PASSED" : $"{failures} CHECK(S) FAILED");
        string text = report.ToString();
        Debug.Log(text);
        try { File.WriteAllText(Path.Combine(Application.dataPath, "..", "Build5_SmokeRun.txt"), text); }
        catch (System.Exception e) { Debug.LogWarning("Could not write Build5_SmokeRun.txt: " + e.Message); }

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
        if (quitWhenDone) UnityEditor.EditorApplication.Exit(failures == 0 ? 0 : 1);
#endif
        Destroy(gameObject);
    }

    IEnumerator RunOne(ScenarioConfig s)
    {
        Line($"== {s.teachingOrder}. {s.displayName} ({s.experience}, lead dial: {s.leadDial}) ==");
        foreach (string p in s.Validate()) Check(false, "asset: " + p);

        ScenarioSession.Selected = s;
        SceneManager.LoadScene(ScenarioSession.GameSceneName);
        yield return null;

        GameManager gm = null;
        float timeout = Time.realtimeSinceStartup + 20f;
        while ((gm == null || !gm.GameReady) && Time.realtimeSinceStartup < timeout)
        {
            gm = FindAnyObjectByType<GameManager>();
            yield return null;
        }
        if (!Check(gm != null && gm.GameReady, "GamePlay scene loaded and GameManager ready")) { Line(""); yield break; }
        Check(gm.Scenario == s, $"GameManager is running '{gm.Scenario?.displayName}'");

        // Board
        TileManager tm = TileManager.instance;
        int spaces = tm.Columns * tm.Rows;
        Check(spaces == s.board.SpaceCount, $"board renders {tm.Columns} x {tm.Rows} = {spaces} spaces");
        Check(tm.OpenSquares == s.OpenSquareCount(), $"{tm.OpenSquares} open squares (setup card: {s.OpenSquareCount()}), {s.tiles.Count} tiles");
        Line($"   adjacency re-derived: {tm.AdjacencyEdges} links between open squares");
        Check(tm.StartZonesConnected(), "an orthogonal path of open squares joins the two start zones");
        int tilesOk = 0;
        foreach (TilePlacement t in s.tiles)
            if (tm.GetSpace(t.square) != null && tm.GetSpace(t.square).Terrain == t.type) tilesOk++;
        Check(tilesOk == s.tiles.Count, $"{tilesOk}/{s.tiles.Count} tiles on the right squares");
        if (s.chokepoint.x >= 0)
        {
            Space choke = tm.GetSpace(s.chokepoint);
            int crossings = 0;
            foreach (Space n in choke.neighbors) if (n.id[0] == s.chokepoint.x) crossings++;
            Check(choke.Terrain == TerrainType.Bridge && crossings == 2,
                  $"chokepoint ({s.chokepoint.x},{s.chokepoint.y}) is a {choke.Terrain} linking {crossings} squares across the river");
        }

        // Figures
        foreach (PlayerManager p in gm.players)
        {
            CharacterStart st = s.StartFor(p.Role);
            Vector2Int at = p.currSpace != null ? p.currSpace.Square : new Vector2Int(-1, -1);
            int hand = p.Inventory != null ? p.Inventory.cards.Count : -1;
            int expected = gm.WholeDeckInHand
                ? hand + (p.Inventory != null ? p.Inventory.deck.Count : 0)   // whole deck in hand: nothing left face down
                : st.Keep(p.Role == CharacterRole.Villain) + (p.Role == CharacterRole.Villain ? s.villainMustHave.Count : 0);
            Check(at == st.square, $"{p.Role} on pad {st.padLabel} at ({at.x},{at.y}); " +
                                   $"HP {p.playerData.hitPoints}, pts {p.playerData.actionPoints}/{p.playerData.maxActionPoints}, " +
                                   $"hand {hand} (expected {expected}): {p.Inventory?.HandText()}");
            if (hand != expected) Line($"   note: {p.Role}'s deck had fewer cards than the scenario asks to keep");
        }
        if (MinionManager.instance != null)
            Line($"   minion cap {MinionManager.instance.Cap} (figures available {s.minionFiguresAvailable}, heroes on board)");

        // Turn loop: one full round plus one turn
        int players = gm.players.Count;
        PlayerManager first = gm.CurrentPlayer;
        Dictionary<PlayerManager, int> ptsBefore = new Dictionary<PlayerManager, int>();
        for (int i = 0; i < players; i++)
        {
            PlayerManager actor = gm.CurrentPlayer;
            if (actor == null) break;
            if (i == players - 1) foreach (PlayerManager p in gm.players) { p.playerData.actionPoints = Mathf.Max(0, p.playerData.actionPoints - 1); ptsBefore[p] = p.playerData.actionPoints; }
            int before = gm.TurnsStarted;
            gm.OnEndTurnPressed();
            float t = Time.realtimeSinceStartup + 5f;
            while (gm.TurnsStarted == before && !gm.IsOver && Time.realtimeSinceStartup < t) yield return null;
            if (i == 0) Check(gm.CurrentPlayer != actor && gm.CurrentPlayer != null,
                              $"turn passes: {actor.name} ended turn, now {gm.CurrentPlayer?.name}'s turn (round {gm.Round})");
        }
        Check(gm.Round == 2 && gm.CurrentPlayer == first, $"after {players} turns it is round {gm.Round} and {first.name} acts again");
        bool refilled = true;
        foreach (var kv in ptsBefore)
            if (kv.Key.playerData.actionPoints != BalanceConfig.Current.PointsAfterRound(kv.Value, kv.Key.playerData.maxActionPoints)) refilled = false;
        Check(refilled, $"end of round: every character regained {BalanceConfig.Current.actionPointsPerRound} point (BalanceConfig, change B8-2)");
        Check(!gm.IsOver, $"game still running; win = {s.VictoryText()}, limit = {s.RoundLimitText()}");
        Line("");
    }

    bool Check(bool ok, string what)
    {
        if (!ok) failures++;
        Line($"  [{(ok ? "PASS" : "FAIL")}] {what}");
        return ok;
    }

    void Line(string s) => report.AppendLine(s);
}
