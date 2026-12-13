using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

// Sprint 3 evidence: opens every screen, captures it, measures its colours, captures the four phases of every feedback
// moment, and times how long each committed action takes to change the picture. Writes to Docs/Sprint3.
// Started by Convergence > Sprint 3 > Run Evidence. It presses the same methods the buttons press. Two things are forced
// so the run is short: the hit points tick (5 damage) and the win (the Villain set to 0 HP).
public class Sprint3EvidenceRunner : MonoBehaviour
{
    public const string RequestKey = "Sprint3.Evidence.Requested", QuitKey = "Sprint3.Evidence.Quit", SmallKey = "Sprint3.Evidence.Small";
    const int Seed = 410;
    string shots, frames;
    readonly StringBuilder colours = new StringBuilder(), times = new StringBuilder();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
#if UNITY_EDITOR
        if (!UnityEditor.SessionState.GetBool(RequestKey, false)) return;
        UnityEditor.SessionState.SetBool(RequestKey, false);
        var go = new GameObject("Sprint 3 Evidence Runner");
        DontDestroyOnLoad(go);
        go.AddComponent<Sprint3EvidenceRunner>();
#endif
    }

    IEnumerator Start()
    {
        shots = Path.GetFullPath("Docs/Sprint3/screens");
#if UNITY_EDITOR
        if (UnityEditor.SessionState.GetBool(SmallKey, false)) { UnityEditor.SessionState.SetBool(SmallKey, false); yield return Small(); yield break; }
#endif
        frames = Path.GetFullPath("Docs/Sprint3/moments");
        Directory.CreateDirectory(shots);
        Directory.CreateDirectory(frames);
        colours.AppendLine("Share of each capture (1920 x 1080) that is exactly a palette colour");
        colours.AppendLine("edges = pixels that are not: smoothed edges of text and shapes (and the photographs on the Palette screen).");
        colours.AppendLine("Accent must stay at or under 20%.\n");
        colours.AppendLine($"{"screen",-22}{"paper",8}{"ink",8}{"domin.",8}{"second.",8}{"accent",8}{"edges",8}   largest other colour");
        times.AppendLine("From the press to the first changed frame (the rule is under 0.5 s)\n");

        yield return Wait(1f);
        yield return Shot("2_StartScreen");
#if UNITY_EDITOR
        yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Ysabelle/Sprint3/Palette.unity", new LoadSceneParameters(LoadSceneMode.Single));
#endif
        yield return Wait(0.5f);
        yield return Shot("1_Palette");
        SceneManager.LoadScene("ScenarioSelect"); yield return Wait(0.8f);
        yield return Shot("3_ScenarioSelect");
        FindAnyObjectByType<ScenarioSelectMenu>().Select(ScenarioSession.All().First(s => !s.ruleSheetSetup && s.tiles.Count > 5));
        yield return Wait(0.2f);
        yield return Shot("3b_ScenarioSelect_Map");
        ScenarioSession.Selected = ScenarioSession.All().First(s => s.ruleSheetSetup);

        SceneManager.sceneLoaded += SeedIt;
        SceneManager.LoadScene("GamePlay"); yield return null;
        SceneManager.sceneLoaded -= SeedIt;
        GameManager gm = FindAnyObjectByType<GameManager>();
        while (gm.Setup == null || gm.Setup.StepsDone.Count < 9) yield return null;
        yield return Wait(0.1f);
        yield return Shot("4_Setup");
        while (!gm.GameReady || gm.CurrentPlayer == null || !gm.CurrentPlayer.IsTurn) yield return null;
        yield return Wait(1f);
        GameHud hud = GameHud.Instance;
        yield return Shot("5_Turn");

        HelpPanel help = FindAnyObjectByType<HelpPanel>();
        help.Open(); yield return Wait(0.2f);
        yield return Shot("9_PlayerAid_Side1");
        help.Flip(); yield return Wait(0.2f);
        yield return Shot("9b_PlayerAid_Side2");
        help.Close();

        bool handShown = false, aimed = false, refused = false, villain = false, moved = false, carded = false;
        for (int turn = 0; turn < 24 && !(aimed && villain && moved && carded); turn++)
        {
            PlayerManager p = gm.CurrentPlayer;
            while (p == null || !p.IsTurn) { p = gm.CurrentPlayer; yield return null; }
            yield return Wait(0.5f);
            bool isVillain = p.team == Team.VILLAIN && !p.isMinion;
            if (isVillain && !villain) { villain = true; yield return Shot("6b_VillainTurn"); }
            if (!p.isMinion && !handShown)
            {
                handShown = true;
                yield return Response("Open the hand (Play 1 card)", hud.ToggleHand);
                yield return Wait(0.3f);
                yield return Shot("6_Hand");
                hud.CloseHand();
            }
            if (!refused && p.team == Team.HERO)
            {
                refused = true;
                yield return Response("Refused action (Revive with nobody down)", hud.Revive);
                yield return Wait(0.2f);
                yield return Shot("8_Refusal");
                yield return Wait(4f);
            }
            if (!p.isMinion)
            {
                // toward the other side, like a player would
                List<Space> reach = TileManager.instance.GetValidMovementSpaces(p.currSpace, p.playerData.movement);
                Space to = reach.OrderBy(s => gm.players.Where(o => o.team != p.team).Min(o => Mathf.Abs(o.currSpace.id[0] - s.id[0]) + Mathf.Abs(o.currSpace.id[1] - s.id[1]))).FirstOrDefault();
                if (to != null)
                {
                    if (!moved) yield return Frames("FigureMoved", () => p.PlaceCharacter(to));
                    else yield return Response("Move a figure", () => p.PlaceCharacter(to));
                    moved = true;
                    yield return Wait(0.4f);
                }
                ActionCard[] hand = p.Inventory.cards.ToArray();
                int self = System.Array.FindIndex(hand, c => c.Cost > 0 && c.WhyNot(p) == null && (c is RageCard || c.GetType().Name is "DefensiveStanceCard" or "HasteCard" or "MeditationCard"));
                int aim = System.Array.FindIndex(hand, c => c.WhyNot(p) == null && c.face.type == CardType.ATTACK);
                if (!carded && self >= 0 && self < 3)
                {
                    hud.ToggleHand(); yield return Wait(0.3f);
                    yield return Frames("CardPlayed", () => hud.Use(self), "PointsSpent");
                    yield return Wait(0.5f);
                    if (p.IsTargeting) p.ExitTargetingMode();
                    else { carded = true; yield return Shot("7b_CardInPlay"); }
                }
                else if (!aimed && aim >= 0 && aim < 3)
                {
                    hud.ToggleHand(); yield return Wait(0.3f);
                    yield return Response("Play a card", () => hud.Use(aim));
                    yield return Wait(0.8f);
                    if (p.IsTargeting) 
                    {
                        aimed = true;
                        yield return Shot("7_ChooseTarget");
                        p.ExitTargetingMode();
                        var dice = FindAnyObjectByType<SpaceButtonRoll>().diceScript;
                        dice.RollMany(4, 1, null);
                        yield return Wait(0.2f);
                        PlayerManager before = gm.CurrentPlayer;
                        hud.EndTurn();                       // backlog T-03: must do nothing while the dice are moving
                        yield return Wait(0.3f);
                        times.AppendLine($"End turn pressed while the dice roll: {(gm.CurrentPlayer == before && before.IsTurn ? "nothing happened (correct)" : "THE TURN ENDED")}");
                        yield return Shot("7d_DiceRolling");
                        while (dice.state == 1) yield return null;
                        yield return Wait(0.3f);
                        yield return Shot("7c_Dice");
                        while (dice.IsBusy) yield return null;
                    }
                }
            }
            yield return Wait(0.3f);
            if (turn == 1) yield return Frames("TurnPassed", hud.EndTurn);
            else yield return Response("End turn", hud.EndTurn);
            yield return Wait(0.5f);
        }

        while (gm.CurrentPlayer == null || !gm.CurrentPlayer.IsTurn) yield return null;
        yield return Wait(0.6f);
        PlayerManager hurt = gm.players.First(x => x.team == Team.HERO);
        yield return Frames("HitPointsTick", () => hurt.playerData.TakeDamage(5));
        yield return Wait(0.5f);
        yield return Frames("GameWon", () => gm.players.First(x => x.team == Team.VILLAIN).playerData.TakeDamage(999));
        yield return Wait(1.5f);
        yield return Shot("10_Result");

        SceneManager.LoadScene("CardGallery"); yield return Wait(0.8f);
        yield return Shot("11_CardGallery");

        File.WriteAllText("Docs/Sprint3/ColourShares.txt", colours.ToString());
        File.WriteAllText("Docs/Sprint3/ResponseTimes.txt", times.ToString());
        Debug.Log(colours + "\n" + times + $"\nEVIDENCE aimed={aimed} villain={villain} moved={moved} carded={carded}");
#if UNITY_EDITOR
        bool quit = UnityEditor.SessionState.GetBool(QuitKey, false);
        UnityEditor.EditorApplication.isPlaying = false;
        if (quit) UnityEditor.EditorApplication.Exit(0);
#endif
    }

    // The screens with the most small text again at 1280 x 720, the size the handout asks text to be readable at.
    IEnumerator Small()
    {
        shots = Path.GetFullPath("Docs/Sprint3/screens_720p");
        Directory.CreateDirectory(shots);
        yield return Wait(1f);
        yield return Shot("StartScreen");
        SceneManager.LoadScene("ScenarioSelect"); yield return Wait(0.8f);
        yield return Shot("ScenarioSelect");
        ScenarioSession.Selected = ScenarioSession.All().First(s => s.ruleSheetSetup);
        SceneManager.sceneLoaded += SeedIt;
        SceneManager.LoadScene("GamePlay"); yield return null;
        SceneManager.sceneLoaded -= SeedIt;
        GameManager gm = FindAnyObjectByType<GameManager>();
        while (!gm.GameReady || gm.CurrentPlayer == null || !gm.CurrentPlayer.IsTurn) yield return null;
        yield return Wait(0.8f);
        GameHud.Instance.Revive(); yield return Wait(0.3f);
        yield return Shot("Turn_Refusal");
        yield return Wait(4f);
        GameHud.Instance.ToggleHand(); yield return Wait(0.3f);
        yield return Shot("Hand");
        GameHud.Instance.CloseHand();
        FindAnyObjectByType<HelpPanel>().Open(); yield return Wait(0.3f);
        yield return Shot("PlayerAid");
        Debug.Log("EVIDENCE small done");
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
        UnityEditor.EditorApplication.Exit(0);
#endif
    }

    static void SeedIt(Scene s, LoadSceneMode m) => FindAnyObjectByType<GameManager>().SetupSeed = Seed;

    static IEnumerator Wait(float s) { float t = Time.realtimeSinceStartup + s; while (Time.realtimeSinceStartup < t) yield return null; }

    // ---------------- captures ----------------

    IEnumerator Shot(string name)
    {
        yield return new WaitForEndOfFrame();
        var t = ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Path.Combine(shots, name + ".png"), t.EncodeToPNG());
        Measure(name, t.GetPixels32());
        Destroy(t);
    }

    void Measure(string name, Color32[] px)
    {
        var five = Enumerable.Range(0, 5).Select(i => (Color32)Palette.Current[(PaletteRole)i].color).ToArray();
        var count = new int[5];
        var other = new Dictionary<int, int>();
        foreach (Color32 c in px)
        {
            int hit = System.Array.FindIndex(five, f => Mathf.Abs(f.r - c.r) <= 1 && Mathf.Abs(f.g - c.g) <= 1 && Mathf.Abs(f.b - c.b) <= 1);
            if (hit >= 0) { count[hit]++; continue; }
            int key = c.r << 16 | c.g << 8 | c.b;
            other.TryGetValue(key, out int n);
            other[key] = n + 1;
        }
        float P(int n) => 100f * n / px.Length;
        var top = other.OrderByDescending(o => o.Value).FirstOrDefault();
        colours.AppendLine($"{name,-22}{string.Concat(count.Select(n => $"{P(n),7:0.0}%"))}{P(other.Values.Sum()),7:0.0}%   #{top.Key:X6} {P(top.Value):0.00}%");
    }

    // Holds each phase of the named moment long enough to capture it.
    IEnumerator Frames(string moment, System.Action press, string alongside = null)
    {
        var waiting = new Queue<string>();
        Feel.OnPhase = (m, phase) =>
        {
            string key = new string(System.Globalization.CultureInfo.InvariantCulture.TextInfo.ToTitleCase(m.name).Where(c => c != ' ').ToArray());
            if (key != moment && key != alongside) return;
            float[] s = { m.before, m.anticipation, m.impact, m.settle };
            waiting.Enqueue($"{key}_{(int)phase + 1}_{phase.ToString().ToUpperInvariant()}_{s[(int)phase]:0.00}s");
            Feel.Hold = true;
        };
        press();
        for (float end = Time.realtimeSinceStartup + 3f; Time.realtimeSinceStartup < end;)
        {
            if (waiting.Count == 0) { yield return null; continue; }
            yield return new WaitForEndOfFrame();
            var t = ScreenCapture.CaptureScreenshotAsTexture();
            while (waiting.Count > 0) File.WriteAllBytes(Path.Combine(frames, waiting.Dequeue() + ".png"), t.EncodeToPNG());
            Destroy(t);
            Feel.Hold = false;
            end = Time.realtimeSinceStartup + 2f;
        }
        Feel.OnPhase = null;
        Feel.Hold = false;
    }

    // Presses, then compares frames until the picture changes. Reading a frame back is slow, so these are upper bounds.
    IEnumerator Response(string what, System.Action press)
    {
        yield return new WaitForEndOfFrame();
        Color32[] was = Grab();
        yield return null;
        float at = Time.realtimeSinceStartup;
        press();
        float waited = 0f;
        for (int i = 0; i < 60; i++)
        {
            yield return new WaitForEndOfFrame();
            waited = Time.realtimeSinceStartup - at;
            Color32[] now = Grab();
            int changed = 0;
            for (int k = 0; k < now.Length; k++) if (now[k].r != was[k].r || now[k].g != was[k].g) changed++;
            if (changed > 400) break;
        }
        times.AppendLine($"{what,-44}{waited,7:0.000} s");
    }

    static Color32[] Grab()
    {
        var t = ScreenCapture.CaptureScreenshotAsTexture();
        Color32[] px = t.GetPixels32();
        Destroy(t);
        return px;
    }
}
