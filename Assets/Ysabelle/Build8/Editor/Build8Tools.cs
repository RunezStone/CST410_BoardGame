using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using Convergence.Rules;

// Build 8 menu: Convergence > Build 8.
//   Select Balance Config      opens the one asset that holds every shared balance number (for the tuning demo).
//   Run Literal Audit          lists every number left in a gameplay script and shows none of them is a balance number.
//   Run Tuning Check           runs the rules engine with the table's before and after values for both Build 8
//                              changes, by editing the asset only (no code), and writes what came out.
// Batch: Unity.exe -batchmode -projectPath . -executeMethod Build8Tools.Batch -quit
public static class Build8Tools
{
    const string AssetPath = "Assets/Ysabelle/Build8/Resources/Balance/BalanceConfig.asset";
    const string AuditFile = "Build8_LiteralAudit.txt";
    const string TuningFile = "Build8_TuningCheck.txt";

    [MenuItem("Convergence/Build 8/Select Balance Config")]
    public static void SelectConfig()
    {
        var asset = AssetDatabase.LoadAssetAtPath<BalanceConfig>(AssetPath);
        Selection.activeObject = asset;
        EditorGUIUtility.PingObject(asset);
    }

    [MenuItem("Convergence/Build 8/Run Literal Audit")]
    public static void RunLiteralAudit()
    {
        string report = LiteralAudit(out int unexplained);
        File.WriteAllText(AuditFile, report);
        Debug.Log($"Build 8 literal audit: {unexplained} unexplained number(s). Written to {AuditFile}.");
    }

    [MenuItem("Convergence/Build 8/Run Tuning Check")]
    public static void RunTuningCheck()
    {
        string report = TuningCheck(out int failures);
        File.WriteAllText(TuningFile, report);
        Debug.Log($"Build 8 tuning check: {(failures == 0 ? "all passed" : failures + " failed")}. Written to {TuningFile}.");
    }

    public static void Batch()
    {
        RunLiteralAudit();
        RunTuningCheck();
    }

    // ================================================================== literal audit

    // The scripts that play the game: the GamePlay scene's cards, characters and turn loop, the rules engine,
    // the scenario and board data types, and the config itself. Not in scope, and why:
    //   Editor/ folders           one-time asset generators and evidence tools (they run in the Editor, not in play)
    //   RuleCheckRun, RuleLab     test fixtures: they place figures on chosen squares to reproduce a rule
    //   UI, camera, menus, dice physics, obstacle course   presentation, not balance
    static readonly string[] Scope =
    {
        "Assets/Ysabelle/Cards", "Assets/Ysabelle/Player", "Assets/Ysabelle/Game",
        "Assets/Ysabelle/Build4/Rules", "Assets/Ysabelle/Build5/Scenarios",
        "Assets/Ysabelle/Build7/Rules", "Assets/Ysabelle/Build7/Scripts", "Assets/Ysabelle/Build8/Scripts",
        "Assets/Scripts/Space.cs", "Assets/Scripts/TileManager.cs",
    };
    static readonly string[] OutOfScope = { "/Editor/", "RuleCheckRun.cs", "RuleLab.cs" };

    // A number in code that is not a balance number: 0, 1 and -1 (empty, one, "not set").
    static bool Trivial(string number)
    {
        string n = number.TrimEnd('f', 'F', 'd', 'D', 'm', 'M');
        return double.TryParse(n, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double v)
               && (v == 0 || v == 1);
    }

    static readonly Regex StringLiteral = new Regex(@"\$?@?""(?:[^""\\]|\\.)*""|'(?:[^'\\]|\\.)'");
    static readonly Regex Number = new Regex(@"(?<![A-Za-z_0-9.])(\d+(?:\.\d+)?[fFdDmM]?)(?![A-Za-z_0-9])");

    public static string LiteralAudit(out int unexplained)
    {
        var files = new List<string>();
        foreach (string s in Scope)
        {
            if (File.Exists(s)) files.Add(s);
            else if (Directory.Exists(s)) files.AddRange(Directory.GetFiles(s, "*.cs", SearchOption.AllDirectories));
        }
        files = files.Select(f => f.Replace('\\', '/')).Where(f => !OutOfScope.Any(f.Contains)).Distinct().OrderBy(f => f).ToList();

        var flagged = new List<string>();
        var explained = new List<string>();
        foreach (string file in files)
        {
            string[] lines = File.ReadAllLines(file);
            // A whole file of presentation (UI layout, colours, phase ids) says so once on its first line.
            string fileNote = lines.Length > 0 && lines[0].Contains("literal-audit: presentation") ? "not balance" : "";
            bool inBlockComment = false;
            for (int i = 0; i < lines.Length; i++)
            {
                string raw = lines[i];
                string code = raw;
                if (inBlockComment)
                {
                    int end = code.IndexOf("*/", StringComparison.Ordinal);
                    if (end < 0) continue;
                    code = code.Substring(end + 2);
                    inBlockComment = false;
                }
                string trimmed = code.TrimStart();
                if (trimmed.StartsWith("//") || trimmed.StartsWith("[")) continue;   // comments, attributes (Tooltip, Header)
                code = StringLiteral.Replace(code, "\"\"");
                int comment = code.IndexOf("//", StringComparison.Ordinal);
                string note = comment >= 0 ? code.Substring(comment) : "";
                if (comment >= 0) code = code.Substring(0, comment);
                int block = code.IndexOf("/*", StringComparison.Ordinal);
                if (block >= 0) { inBlockComment = !code.Substring(block).Contains("*/"); code = code.Substring(0, block); }

                var numbers = Number.Matches(code).Cast<Match>().Select(m => m.Value).Where(n => !Trivial(n)).ToList();
                if (numbers.Count == 0) continue;
                string where = $"{file}:{i + 1}  [{string.Join(", ", numbers)}]  {raw.Trim()}";
                if (note.Contains("not balance") || fileNote != "") explained.Add(where);
                else flagged.Add(where);
            }
        }

        unexplained = flagged.Count;
        var sb = new StringBuilder();
        sb.AppendLine($"Build 8 literal audit - {DateTime.Now:yyyy-MM-dd HH:mm} - Unity {Application.unityVersion}");
        sb.AppendLine("Every number other than 0 and 1 in the scripts that play the game. A balance number in a script is a failure;");
        sb.AppendLine("a number that is not balance must say so on its line (\"// not balance: why\"), or its file must say on line 1");
        sb.AppendLine("that the whole file is presentation (\"// literal-audit: presentation only - why\").");
        sb.AppendLine($"Scope: {string.Join(", ", Scope)}");
        sb.AppendLine("Out of scope: Editor/ folders (asset generators and evidence tools), RuleCheckRun and RuleLab (test fixtures), UI, camera, menus, dice physics.");
        sb.AppendLine($"{files.Count} files scanned.");
        sb.AppendLine();
        sb.AppendLine($"== Balance numbers still in a script: {flagged.Count} ==");
        foreach (string f in flagged) sb.AppendLine("  " + f);
        if (flagged.Count == 0) sb.AppendLine("  none. Every balance number is on the BalanceConfig asset, a Card asset or a Scenario asset.");
        sb.AppendLine();
        sb.AppendLine($"== Numbers that are not balance, each marked on its line or its file: {explained.Count} ==");
        foreach (string e in explained) sb.AppendLine("  " + e);
        sb.AppendLine();
        sb.AppendLine($"RESULT: {(flagged.Count == 0 ? "PASS" : "FAIL")} ({flagged.Count} unexplained)");
        return sb.ToString();
    }

    // ================================================================== tuning check

    static int fails;
    static StringBuilder tsb;

    static void Line(string s) => tsb.AppendLine(s);
    static void Check(bool ok, string what)
    {
        if (!ok) fails++;
        tsb.AppendLine($"   {(ok ? "PASS" : "FAIL")}  {what}");
    }

    // Edit a copy of the asset, run, put the real asset back. This is what the Inspector edit in the video does.
    static T With<T>(Action<BalanceConfig> edit, Func<T> run)
    {
        BalanceConfig real = BalanceConfig.Current;
        BalanceConfig copy = UnityEngine.Object.Instantiate(real);
        edit(copy);
        BalanceConfig.Use(copy);
        try { return run(); }
        finally { BalanceConfig.Use(real); UnityEngine.Object.DestroyImmediate(copy); }
    }

    static readonly (Role, int, int)[] Figures =
        { (Role.Fighter, 4, 4), (Role.Villain, 4, 12), (Role.Monk, 2, 2), (Role.Wizard, 6, 2), (Role.Cleric, 8, 2) };

    // Change B8-2: the Fighter ends a round on 1 action point. How many does it have after the end of the round?
    static int FighterPointsAfterRound()
    {
        var m = RuleLab.Setup(null, DiceLabConfig.DefaultSeed, Role.Fighter, Figures);
        var s = m.State;
        var f = RuleLab.Get(s, Role.Fighter);
        f.points = 1;
        int round = s.round;
        int guard = 0;
        while (s.round == round && guard++ < s.turnOrder.Count * 2) m.Attempt(RuleLab.End(s.Active));
        return f.points;
    }

    // Change B8-1: two of the four Heroes are downed and two minions stand. Is Summon still legal?
    static (int limit, bool summonOffered) MinionLimitWithTwoHeroesDown()
    {
        var figures = Figures.Concat(new[] { (Role.Minion, 3, 10), (Role.Minion, 5, 10) }).ToArray();
        var m = RuleLab.Setup(null, DiceLabConfig.DefaultSeed, Role.Villain, figures);
        var s = m.State;
        RuleLab.Get(s, Role.Monk).hp = 0;
        RuleLab.Get(s, Role.Wizard).hp = 0;
        var v = RuleLab.Get(s, Role.Villain);
        bool offered = LegalMoves.For(s, v).Any(a => a.card != null && a.card.name == CardCatalog.SummonName);
        return (Rulings.MinionLimit(s.HeroesNotDowned), offered);
    }

    public static string TuningCheck(out int failures)
    {
        fails = 0;
        tsb = new StringBuilder();
        BalanceConfig b = BalanceConfig.Current;
        Line($"Build 8 tuning check - {DateTime.Now:yyyy-MM-dd HH:mm} - Unity {Application.unityVersion}");
        Line("Each block runs the same rules-engine situation with different values on the BalanceConfig asset.");
        Line("Only the asset changes between runs; no script is edited. The live asset is put back after every run.");
        Line($"Asset: {AssetPath}");
        foreach (string p in b.Validate()) Check(false, "asset problem: " + p);
        Line("");

        // ---- B8-2
        Line("== Change B8-2: \"At the end of every round, you get another action point.\" (actionPointsPerRound) ==");
        Line("   The Fighter (maximum 3) ends round 1 on 1 action point.");
        int before2 = With(c => c.actionPointsPerRound = 0, FighterPointsAfterRound);
        int after2 = With(c => c.actionPointsPerRound = 1, FighterPointsAfterRound);
        int tuned2 = With(c => c.actionPointsPerRound = 2, FighterPointsAfterRound);
        int overMax = With(c => { c.actionPointsPerRound = 3; c.roundPointsOverMax = 0; }, FighterPointsAfterRound);
        Check(before2 == 1, $"before the table change (actionPointsPerRound 0): Fighter starts round 2 on {before2}");
        Check(after2 == 2, $"after the table change (actionPointsPerRound 1):  Fighter starts round 2 on {after2}");
        Check(tuned2 == 3, $"tuned in the Inspector only (actionPointsPerRound 2): Fighter starts round 2 on {tuned2}");
        Check(overMax == 3, $"actionPointsPerRound 3 with roundPointsOverMax 0: capped at the card maximum, {overMax}");
        Check(b.actionPointsPerRound == 1, $"the live asset holds the table's value: actionPointsPerRound = {b.actionPointsPerRound}");
        Line("");

        // ---- B8-1
        Line("== Change B8-1: \"The number of minions the Villain can summon depends on how many Heroes are on the board.\" ==");
        Line("   4 Heroes, 2 of them downed, 2 minions already on the board. The Villain is choosing an action.");
        var before1 = With(c => { c.minionsPerStandingHero = 0; c.minionLimitFlat = 4; }, MinionLimitWithTwoHeroesDown);
        var after1 = With(c => { c.minionsPerStandingHero = 1; c.minionLimitFlat = 0; }, MinionLimitWithTwoHeroesDown);
        var tuned1 = With(c => { c.minionsPerStandingHero = 2; c.minionLimitFlat = 0; }, MinionLimitWithTwoHeroesDown);
        Check(before1.limit == 4 && before1.summonOffered,
              $"before (minionsPerStandingHero 0, minionLimitFlat 4): limit {before1.limit}, Summon offered: {before1.summonOffered}");
        Check(after1.limit == 2 && !after1.summonOffered,
              $"after  (minionsPerStandingHero 1, minionLimitFlat 0): limit {after1.limit}, Summon offered: {after1.summonOffered} (R-27)");
        Check(tuned1.limit == 4 && tuned1.summonOffered,
              $"tuned in the Inspector only (minionsPerStandingHero 2): limit {tuned1.limit}, Summon offered: {tuned1.summonOffered}");
        Check(b.minionsPerStandingHero == 1 && b.minionLimitFlat == 0,
              $"the live asset holds the table's values: minionsPerStandingHero = {b.minionsPerStandingHero}, minionLimitFlat = {b.minionLimitFlat}");
        Line("");

        // ---- one card number, read by both the engine and the card face
        Line("== A card number: Roundhouse Kick's dice, on its Card asset ==");
        CardData kick = CardData.Find("Roundhouse Kick");
        DiceSpec engineDice = CardCatalog.DeckFor(Role.Monk).First(c => c.name == "Roundhouse Kick").damage;
        Check(engineDice.ToString() == kick.dice.ToString(), $"the engine plays {engineDice}; the Card asset says {kick.dice}");
        Check(kick.EffectText.Contains(kick.dice.ToString()), $"the card face reads: \"{kick.EffectText}\"");
        Line("");

        failures = fails;
        Line($"RESULT: {(fails == 0 ? "all checks passed" : fails + " failed")}");
        return tsb.ToString();
    }
}
