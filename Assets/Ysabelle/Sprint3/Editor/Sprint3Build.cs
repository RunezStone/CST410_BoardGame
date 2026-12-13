using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Convergence.Rules;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TextCore.LowLevel;

// Sprint 3 menu: makes the palette, fonts, timings and Palette scene, and puts the palette on the older assets.
// Build Assets only creates what is missing, so colours and timings tuned in the Inspector are never overwritten.
public static class Sprint3Build
{
    const string Dir = "Assets/Ysabelle/Sprint3";
    const string Res = Dir + "/Resources";
    public const string ScenePath = Dir + "/Palette.unity";

    [MenuItem("Convergence/Sprint 3/Select Palette")]
    static void SelectPalette() => Selection.activeObject = Palette.Current;
    [MenuItem("Convergence/Sprint 3/Select Feel Timings")]
    static void SelectTimings() => Selection.activeObject = FeelTimings.Current;

    [MenuItem("Convergence/Sprint 3/Build Assets")]
    public static void BuildAssets()
    {
        Directory.CreateDirectory(Res);
        MakePalette();
        MakeTimings();
        OneColourIcons();
        Build6Tools.CreatePlayerAid();
        AssetDatabase.SaveAssets();
        Build6Tools.BuildCardPrefab();
        MakePaletteScene();
        MakeStartScreen();
        AssetDatabase.SaveAssets();
        int fails = Build6Tools.ParityCheck();
        Debug.Log($"Sprint 3 assets built. Build 6 parity: {fails} failure(s).");
    }

    public static void Batch()
    {
        BuildAssets();
        CountMoments();
        EditorApplication.Exit(0);
    }

    // ---------------- palette, fonts, flat material ----------------

    static void MakePalette()
    {
        string path = Res + "/Palette.asset";
        if (AssetDatabase.LoadAssetAtPath<Palette>(path) != null) return;

        TMP_FontAsset regular = MakeFont(Dir + "/Fonts/Inter-Regular.ttf"), semi = MakeFont(Dir + "/Fonts/Inter-SemiBold.ttf");
        regular.fontWeightTable[7].regularTypeface = semi;   // weight 700: what bold text asks for
        EditorUtility.SetDirty(regular);
        var ti = (TextureImporter)AssetImporter.GetAtPath(Dir + "/Logo.png");
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.mipmapEnabled = false;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.SaveAndReimport();

        var p = ScriptableObject.CreateInstance<Palette>();
        p.paper = Swatch("E2E2E0", "ground: the board, cards and panels", "the blank card stock on the table", "Paper");
        p.ink = Swatch("121013", "text, outlines, board lines, icons and dice", "the black dice case", "Ink");
        p.dominant = Swatch("2E6267", "the heroes, the main button, the river", "the teal robe on the Wizard figure", "Dominant");
        p.secondary = Swatch("D4856E", "the Villain's side, houses and bridges", "the orange house tile for the board", "Secondary");
        p.accent = Swatch("B36AA5", "what needs you now: targets, refusals, points and HP changing", "the magenta hat on the Cleric figure", "Accent");
        p.regular = regular; p.semiBold = semi; p.logo = AssetDatabase.LoadAssetAtPath<Sprite>(Dir + "/Logo.png");
        AssetDatabase.CreateAsset(p, path);

        var flat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        AssetDatabase.CreateAsset(flat, Res + "/PaletteFlat.mat");
        AssetDatabase.SaveAssets();
    }

    static Palette.Swatch Swatch(string hex, string job, string from, string crop)
    {
        ColorUtility.TryParseHtmlString("#" + hex, out Color c);
        return new Palette.Swatch { color = c, job = job, sampledFrom = from, photo = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Art/Reference/Palette_{crop}.png") };
    }

    static TMP_FontAsset MakeFont(string ttf)
    {
        var font = AssetDatabase.LoadAssetAtPath<Font>(ttf);
        var a = TMP_FontAsset.CreateFontAsset(font, 72, 8, GlyphRenderMode.SDFAA, 1024, 1024);
        string chars = new string(Enumerable.Range(32, 95).Select(i => (char)i).ToArray()) + " ·×–—…‘’“”•→←≥≤✓°é";
        if (!a.TryAddCharacters(chars, out string missing)) Debug.LogWarning($"{font.name} has no glyph for: {missing}");
        string path = $"{Dir}/Fonts/{font.name} SDF.asset";
        AssetDatabase.CreateAsset(a, path);
        a.atlasTexture.name = font.name + " Atlas";
        a.material.name = font.name + " Material";
        AssetDatabase.AddObjectToAsset(a.atlasTexture, a);
        AssetDatabase.AddObjectToAsset(a.material, a);
        a.material.SetFloat(ShaderUtilities.ID_FaceDilate, 0.1f);   // small text was drawing thinner than the face is
        a.atlasPopulationMode = AtlasPopulationMode.Static;
        EditorUtility.SetDirty(a);
        return a;
    }

    // ---------------- moments ----------------

    static void MakeTimings()
    {
        string path = Res + "/FeelTimings.asset";
        if (AssetDatabase.LoadAssetAtPath<FeelTimings>(path) != null) return;
        static FeelTimings.Moment M(string name, string when, string shows, float b, float a, float i, float s) =>
            new FeelTimings.Moment { name = name, startsWhen = when, shows = shows, before = b, anticipation = a, impact = i, settle = s };
        var f = ScriptableObject.CreateInstance<FeelTimings>();
        // Starting values from the class timing anchors: 0.1 instant, 0.2 snappy, 0.4 noticeable, 0.6 ceremonial, 1.0 once a game.
        f.cardPlayed = M("Card played", "the click on PLAY THIS CARD", "the card lifts, flies to Card In Play and lands", 0f, 0.06f, 0.12f, 0.06f);
        f.pointsSpent = M("Points spent", "the card's cost is paid", "the spent circles swell and drop off the row", 0f, 0.05f, 0.11f, 0.04f);
        f.hitPointsTick = M("Hit points tick", "damage or healing lands", "that row lights and its number and bar run to the new value", 0f, 0.04f, 0.12f, 0.04f);
        f.figureMoved = M("Figure moved", "the click on a dotted square", "the figure leans back, then slides to its square", 0f, 0.03f, 0.13f, 0.04f);
        f.turnPassed = M("Turn passed", "End turn", "the old banner leaves and the next one lands in its side's colour", 0f, 0.06f, 0.13f, 0.05f);
        f.gameWon = M("Game won", "a win condition is met", "the result grows over the board and says why", 0.2f, 0.25f, 0.15f, 0.4f);
        AssetDatabase.CreateAsset(f, path);
    }

    // How often each moment fires: the rules engine plays 20 whole games and the log lines are counted.
    [MenuItem("Convergence/Sprint 3/Count Moments Per Game")]
    public static void CountMoments()
    {
        const int games = 20, firstSeed = 410, roundCap = 60;
        var pattern = new Dictionary<string, string> {
            ["Card played"] = @"stays in hand", ["Points spent"] = @" pays [1-9]",
            ["Hit points tick"] = @" takes [1-9]\d* \(|back up with|stands up with|\+[1-9]\d* HP|heals the", ["Figure moved"] = @" moves \[",
            ["Turn passed"] = @"Play passes to|Minion turn:" };
        var totals = pattern.Keys.ToDictionary(k => k, k => 0);
        var lab = DiceLabConfig.Load();
        DiceLabConfig.Use(lab);
        int rounds = 0, finished = 0;
        for (int g = 0; g < games; g++)
        {
            DiceService.Reseed(firstSeed + g);
            var lines = new List<string>();
            var state = TurnStateMachine.NewGame(lab, DiceService.Main, lines.Add);
            var machine = new TurnStateMachine(state, new PlaceholderPolicy(), lines.Add);
            while (!machine.GameOver && state.round <= roundCap) machine.Advance();
            rounds += state.round;
            if (machine.GameOver) finished++;
            foreach (var kv in pattern) totals[kv.Key] += lines.Count(l => Regex.IsMatch(l, kv.Value));
        }

        FeelTimings f = FeelTimings.Current;
        var sb = new StringBuilder();
        sb.AppendLine("How often each feedback moment fires, and what that costs");
        sb.AppendLine($"Source: the rules engine played {games} whole games against itself (seeds {firstSeed} to {firstSeed + games - 1}), five players.");
        sb.AppendLine($"{finished} of {games} reached a win; average length {rounds / (float)games:0.0} rounds. The players are the engine's placeholder policy, not people,");
        sb.AppendLine("so these are estimates for setting durations, not playtest results.");
        sb.AppendLine("Rule: a moment that fires more than about 30 times a game must total under 0.25 s.");
        sb.AppendLine();
        sb.AppendLine($"{"moment",-17}{"per game",9}{"before",8}{"antic.",8}{"impact",8}{"settle",8}{"total",8}{"s/game",8}  rule");
        foreach (var m in f.All)
        {
            m.timesPerGame = totals.TryGetValue(m.name, out int n) ? n / (float)games : 1;
            sb.AppendLine($"{m.name,-17}{m.timesPerGame,9:0.0}{m.before,8:0.00}{m.anticipation,8:0.00}{m.impact,8:0.00}{m.settle,8:0.00}{m.Total,8:0.00}{m.SecondsPerGame,8:0.0}  {(m.WithinBudget ? "ok" : "OVER")}");
        }
        EditorUtility.SetDirty(f);
        AssetDatabase.SaveAssets();
        Directory.CreateDirectory("Docs/Sprint3");
        File.WriteAllText("Docs/Sprint3/MomentFrequency.txt", sb.ToString());
        Debug.Log(sb.ToString());
    }

    // ---------------- older assets ----------------

    // The 18 icons keep their shapes and become white on clear, so every screen draws them in the palette's ink.
    static void OneColourIcons()
    {
        foreach (string path in Directory.GetFiles("Assets/Ysabelle/Build6/Icons", "Icon_*.png"))
        {
            var t = new Texture2D(2, 2);
            t.LoadImage(File.ReadAllBytes(path));
            Color32[] px = t.GetPixels32();
            if (px.All(c => c.r == 255 && c.g == 255 && c.b == 255 && (c.a < 120 || c.a == 255))) { Object.DestroyImmediate(t); continue; }
            for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, px[i].a >= 120 ? (byte)255 : px[i].a);   // the colour fills were see-through
            t.SetPixels32(px);
            File.WriteAllBytes(path, t.EncodeToPNG());
            Object.DestroyImmediate(t);
        }
        AssetDatabase.Refresh();
    }

    static void MakePaletteScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        PaperCamera();
        new GameObject("EventSystem", typeof(EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
        new GameObject("Palette Sheet", typeof(RectTransform), typeof(PaletteSheet));
        EditorSceneManager.SaveScene(scene, ScenePath);
    }

    static void PaperCamera()
    {
        var cam = new GameObject("Main Camera", typeof(Camera), typeof(PaletteGraphic)) { tag = "MainCamera" };
        cam.GetComponent<PaletteGraphic>().role = PaletteRole.Paper;
        cam.GetComponent<PaletteGraphic>().Apply();
    }

    static void MakeStartScreen()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Jacob/Start Screen.unity");
        if (Object.FindAnyObjectByType<StartScreen>() != null) return;
        foreach (GameObject go in scene.GetRootGameObjects())
            if (go.GetComponent<Canvas>() != null) Object.DestroyImmediate(go);   // the old grey buttons and backdrop
        new GameObject("Start Screen", typeof(RectTransform), typeof(StartScreen));
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }
}
