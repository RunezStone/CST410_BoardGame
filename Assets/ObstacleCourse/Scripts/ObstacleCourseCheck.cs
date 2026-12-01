using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

// Play-mode check for the obstacle course (Convergence > Obstacle Course > Run Check). Confirms the terrain
// blends at least two textures, all 10 collectables are placed and reachable through the maze, the counter
// UI shows collected and remaining, and picking up every collectable wins. Writes ObstacleCourse_Check.txt.
public class ObstacleCourseCheck : MonoBehaviour
{
    const string RequestKey = "ObstacleCourse.Check.Requested";
    const string QuitKey = "ObstacleCourse.Check.Quit";

#if UNITY_EDITOR
    public static bool Requested
    {
        get => UnityEditor.SessionState.GetBool(RequestKey, false);
        set => UnityEditor.SessionState.SetBool(RequestKey, value);
    }
    public static bool QuitWhenDone
    {
        get => UnityEditor.SessionState.GetBool(QuitKey, false);
        set => UnityEditor.SessionState.SetBool(QuitKey, value);
    }
#else
    public static bool Requested { get => false; set { } }
    public static bool QuitWhenDone { get => false; set { } }
#endif

    readonly StringBuilder report = new StringBuilder();
    int failures;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (!Requested) return;
        Requested = false;
        new GameObject("Obstacle Course Check").AddComponent<ObstacleCourseCheck>();
    }

    IEnumerator Start()
    {
        bool quit = QuitWhenDone;
        QuitWhenDone = false;
        Line($"Obstacle course check - {System.DateTime.Now:yyyy-MM-dd HH:mm}");

        GameManager gm = null;
        float timeout = Time.realtimeSinceStartup + 20f;
        while ((gm == null || !gm.GameReady) && Time.realtimeSinceStartup < timeout)
        {
            gm = FindAnyObjectByType<GameManager>();
            yield return null;
        }
        if (Check(gm != null && gm.GameReady, "scene loaded and GameManager ready"))
            yield return RunChecks(gm);

        Line(failures == 0 ? "ALL CHECKS PASSED" : $"{failures} CHECK(S) FAILED");
        Debug.Log(report.ToString());
        try { File.WriteAllText(Path.Combine(Application.dataPath, "..", "ObstacleCourse_Check.txt"), report.ToString()); }
        catch (System.Exception e) { Debug.LogWarning(e.Message); }

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
        if (quit) UnityEditor.EditorApplication.Exit(failures == 0 ? 0 : 1);
#endif
    }

    IEnumerator RunChecks(GameManager gm)
    {
        ScenarioConfig s = gm.Scenario;
        Check(s != null && s.victoryCondition == VictoryCondition.CollectAll, $"scenario '{s?.displayName}', win: {s?.VictoryText()}");
        foreach (string p in s.Validate()) Check(false, "asset: " + p);

        // Terrain
        Terrain terrain = Terrain.activeTerrain;
        if (Check(terrain != null, "a Unity Terrain is in the scene"))
        {
            TerrainData d = terrain.terrainData;
            List<string> names = new List<string>();
            foreach (TerrainLayer l in d.terrainLayers) names.Add(l.diffuseTexture != null ? l.diffuseTexture.name : "(none)");
            Check(d.terrainLayers.Length >= 2, $"{d.terrainLayers.Length} tiling textures painted: {string.Join(", ", names)}");

            float[,,] a = d.GetAlphamaps(0, 0, d.alphamapResolution, d.alphamapResolution);
            int blended = 0, cells = d.alphamapResolution * d.alphamapResolution;
            int[] dominant = new int[d.terrainLayers.Length];
            for (int z = 0; z < d.alphamapResolution; z++)
                for (int x = 0; x < d.alphamapResolution; x++)
                {
                    int layers = 0, best = 0;
                    for (int k = 0; k < d.terrainLayers.Length; k++)
                    {
                        if (a[z, x, k] > 0.15f) layers++;
                        if (a[z, x, k] > a[z, x, best]) best = k;
                    }
                    if (layers >= 2) blended++;
                    dominant[best]++;
                }
            Check(blended > cells / 10, $"textures blend: {100f * blended / cells:0}% of the terrain mixes two or more layers");
            Line($"   most visible layer by area: {string.Join(", ", System.Array.ConvertAll(dominant, n => $"{100f * n / cells:0}%"))}");

            float maxH = 0f;
            for (int i = 0; i <= 16; i++) for (int j = 0; j <= 16; j++) maxH = Mathf.Max(maxH, d.GetInterpolatedHeight(i / 16f, j / 16f));
            Check(maxH > 4f, $"sculpted: hills rise to {maxH:0.0} m around a flat play area");
        }

        // Character controller settings
        PlayerManager hero = gm.players.Find(p => p.team == Team.HERO);
        CharacterStart st = s.StartFor(hero.Role);
        Check(gm.players.Count == s.playerCount, $"{gm.players.Count} figure on the board ({hero.name})");
        Check(hero.playerData.movement == st.movementOverride, $"{hero.Role} moves {hero.playerData.movement} squares a turn (tuned for the course)");

        // Maze and collectables
        TileManager tm = TileManager.instance;
        Check(tm.OpenSquares == s.OpenSquareCount(), $"maze: {s.tiles.Count} board tiles as walls, {tm.OpenSquares} open squares");
        HashSet<Space> reach = new HashSet<Space> { hero.currSpace };
        Queue<Space> q = new Queue<Space>(reach);
        while (q.Count > 0) foreach (Space n in q.Dequeue().neighbors) if (reach.Add(n)) q.Enqueue(n);
        int reachable = 0;
        foreach (Vector2Int c in s.collectables) if (reach.Contains(tm.GetSpace(c))) reachable++;
        CollectableManager cm = gm.Collectables;
        Check(cm != null && cm.Total == 10, $"{cm?.Total} collectables placed");
        Check(reachable == s.collectables.Count, $"{reachable}/{s.collectables.Count} collectables reachable from the start through the maze");
        Check(cm.CounterText.Contains("0 / 10") && cm.CounterText.Contains("10 remaining"), $"counter UI reads \"{cm.CounterText}\"");

        // Pick them all up (teleporting the hero onto each square) and watch the counter and the win
        int i2 = 0;
        foreach (Vector2Int c in s.collectables)
        {
            if (gm.IsOver) break;
            hero.Teleport(tm.GetSpace(c));
            yield return null;
            yield return null;
            i2++;
            if (i2 == 1) Check(cm.Collected == 1 && cm.CounterText.Contains("9 remaining"), $"after the first pickup the counter reads \"{cm.CounterText}\"");
        }
        float t = Time.realtimeSinceStartup + 5f;
        while (!gm.IsOver && Time.realtimeSinceStartup < t) yield return null;
        Check(cm.AllCollected && gm.IsOver && gm.ResultText.Contains("Heroes"), $"all 10 collected: \"{cm.CounterText}\", game over: {gm.ResultText}");
    }

    bool Check(bool ok, string what)
    {
        if (!ok) failures++;
        Line($"  [{(ok ? "PASS" : "FAIL")}] {what}");
        return ok;
    }

    void Line(string s) => report.AppendLine(s);
}
