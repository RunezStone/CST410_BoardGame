using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using Convergence.Rules;

// Build 9 menu: Convergence > Build 9.
//   Run Manifest Check     counts every component on the component manifest (Docs/Build9/ComponentManifest.md) in the
//                          project and writes Build9_ManifestCheck.txt: box count, project count, the asset that stands for it.
//   Run Cold Start Check   plays Start Screen -> Scenario Select -> GamePlay for every scenario and writes Build9_ColdStart.txt
//                          (see ColdStartRunner).
//   Select Game Box        opens the GameBox asset (pieces, environment cards, dice, minion figures, seats).
//   Open Setup Procedure   opens SetupProcedure.cs, the rule sheet's setup as code.
// Batch: Unity.exe -batchmode -projectPath . -executeMethod Build9Tools.BatchManifest -quit
//        Unity.exe -batchmode -projectPath . -executeMethod Build9Tools.BatchColdStart
public static class Build9Tools
{
    const string ManifestFile = "Build9_ManifestCheck.txt";
    const string GamePlayScene = "Assets/Ysabelle/GamePlay.unity";
    const string GameBoxPath = "Assets/Ysabelle/Build9/Resources/Box/GameBox.asset";
    const string SetupScript = "Assets/Ysabelle/Build9/Scripts/SetupProcedure.cs";

    [MenuItem("Convergence/Build 9/Run Manifest Check")]
    public static void RunManifestCheck()
    {
        string report = ManifestCheck(out int missing);
        File.WriteAllText(ManifestFile, report);
        Debug.Log($"Build 9 manifest check: {(missing == 0 ? "every component is in the project" : missing + " row(s) short")}. Written to {ManifestFile}.");
    }

    [MenuItem("Convergence/Build 9/Run Cold Start Check")]
    public static void RunColdStart()
    {
        if (EditorApplication.isPlaying) return;
        ColdStartRunner.Requested = true;
        EditorApplication.isPlaying = true;
    }

    [MenuItem("Convergence/Build 9/Select Game Box")]
    public static void SelectGameBox()
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameBox>(GameBoxPath);
        Selection.activeObject = asset;
        EditorGUIUtility.PingObject(asset);
    }

    [MenuItem("Convergence/Build 9/Open Setup Procedure")]
    public static void OpenSetup() => AssetDatabase.OpenAsset(AssetDatabase.LoadAssetAtPath<MonoScript>(SetupScript));

    public static void BatchManifest() => RunManifestCheck();

    public static void BatchColdStart()
    {
        ColdStartRunner.QuitEditorWhenDone = true;
        RunColdStart();
    }

    // ================================================================== manifest check

    // The component manifest from the finished box (Complete Paper Prototype, Part 3), row for row.
    // These are the table's counts, typed from the manifest; the check compares the project against them.
    static readonly (string row, int box)[] Manifest =
    {
        ("Board (grid, two start zones)", 1),
        ("Rule sheet", 1),
        ("Hero figures (Fighter, Monk, Wizard, Cleric)", 4),
        ("Villain figure", 1),
        ("Minion figures", 4),
        ("Character stat cards", 5),
        ("Fighter action cards", 6),
        ("Monk action cards", 7),
        ("Wizard action cards", 7),
        ("Cleric action cards", 8),
        ("Villain action cards (Summon is the Must Have)", 7),
        ("Minion card (stats and Bite)", 1),
        ("Environment cards", 8),
        ("Building/roof pieces", 3),
        ("Big rock pieces", 2),
        ("Tree pieces", 3),
        ("Bridge pieces", 2),
        ("River pieces", 2),
        ("d4", 2), ("d6", 7), ("d8", 2), ("d10", 4), ("d12", 2), ("d20", 2),
    };

    public static string ManifestCheck(out int missing)
    {
        missing = 0;
        var sb = new StringBuilder();
        sb.AppendLine($"Build 9 manifest check - {System.DateTime.Now:yyyy-MM-dd HH:mm}");
        sb.AppendLine("Every row of the component manifest, the count in the box, the count found in the project, and what stands for it.");
        sb.AppendLine();

        GameBox box = AssetDatabase.LoadAssetAtPath<GameBox>(GameBoxPath);
        BalanceConfig balance = BalanceConfig.Current;
        List<CardData> cardAssets = AssetDatabase.FindAssets("t:CardData").Select(g => AssetDatabase.LoadAssetAtPath<CardData>(AssetDatabase.GUIDToAssetPath(g)))
                                                 .Where(c => c != null && c.character != CardCharacter.Template).ToList();
        List<ActionCard> prefabCards = AssetDatabase.FindAssets("t:Prefab").Select(g => AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g)))
                                                    .Where(go => go != null).Select(go => go.GetComponent<ActionCard>()).Where(c => c != null).ToList();
        string scene = File.ReadAllText(GamePlayScene);

        int Count(string row)
        {
            switch (row)
            {
                case "Board (grid, two start zones)": return AssetDatabase.FindAssets("t:BoardDefinition").Length;
                case "Rule sheet": return RuleBook.All.Count > 0 && PlayerAid.Load() != null ? 1 : 0;
                case "Hero figures (Fighter, Monk, Wizard, Cleric)":
                    return new[] { "Player_Fighter", "Player_Monk", "Player_Wizard", "Player_Cleric" }.Count(n => scene.Contains("m_Name: " + n + "\n") || scene.Contains("m_Name: " + n + "\r"));
                case "Villain figure": return scene.Contains("m_Name: Player_Warlock") ? 1 : 0;
                case "Minion figures": return File.Exists("Assets/Ysabelle/Player/Warlock/Minion/Minion.prefab") ? box.minionFigures : 0;
                case "Character stat cards":
                    return new[] { CharacterRole.Fighter, CharacterRole.Monk, CharacterRole.Wizard, CharacterRole.Cleric, CharacterRole.Villain }.Count(r => balance.For(r).hp > 0);
                case "Fighter action cards": return Built(CardCharacter.Fighter, Role.Fighter);
                case "Monk action cards": return Built(CardCharacter.Monk, Role.Monk);
                case "Wizard action cards": return Built(CardCharacter.Wizard, Role.Wizard);
                case "Cleric action cards": return Built(CardCharacter.Cleric, Role.Cleric);
                case "Villain action cards (Summon is the Must Have)": return Built(CardCharacter.Villain, Role.Villain);
                case "Minion card (stats and Bite)": return balance.minion.hp > 0 && cardAssets.Any(c => c.character == CardCharacter.Minion) ? 1 : 0;
                case "Environment cards": return box.environmentDeck.Count;
                case "Building/roof pieces": return box.Stock(TerrainType.House).count;
                case "Big rock pieces": return box.Stock(TerrainType.Rock).count;
                case "Tree pieces": return box.Stock(TerrainType.Bush).count;
                case "Bridge pieces": return box.Stock(TerrainType.Bridge).count;
                case "River pieces": return box.Stock(TerrainType.River).count;
            }
            if (row.StartsWith("d") && int.TryParse(row.Substring(1), out int sides))
                return box.dice.Where(d => d.sides == sides).Sum(d => d.count);
            return 0;
        }

        // A character's action card counts as built when the rules engine deals it, it has a Card asset (the face),
        // and a card prefab in GamePlay plays it.
        int Built(CardCharacter who, Role role)
        {
            int n = 0;
            foreach (CardDef def in CardCatalog.DeckFor(role))
            {
                CardData asset = cardAssets.FirstOrDefault(c => c.character == who && CardNames.Same(c.cardName, def.name));
                bool prefab = asset != null && prefabCards.Any(p => p.face == asset);
                if (asset != null && prefab && InScene(prefabCards.First(p => p.face == asset))) n++;
                else sb2.AppendLine($"   {role}: {def.name} -> asset {(asset != null ? "yes" : "NO")}, prefab {(prefab ? "yes" : "NO")}");
            }
            return n;
        }

        bool InScene(ActionCard prefab)
        {
            string guid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(prefab));
            return scene.Contains("guid: " + guid);
        }

        sb.AppendLine($"{"Component",-50} {"Box",4} {"Project",8}  Stands for it in Unity");
        int boxCards = 0, projectCards = 0;
        foreach (var (row, boxCount) in Manifest)
        {
            int found = Count(row);
            if (found < boxCount) missing++;
            if (row.Contains("cards") || row.StartsWith("Minion card")) { boxCards += boxCount; projectCards += found; }
            sb.AppendLine($"{row,-50} {boxCount,4} {found,8}  {(found >= boxCount ? "" : "SHORT  ")}{Where(row, box)}");
        }
        sb.AppendLine();
        sb.AppendLine($"Cards in the box: {boxCards} (action, stat, minion and environment cards). In the project: {projectCards}.");
        if (sb2.Length > 0) { sb.AppendLine(); sb.AppendLine("Cards not fully built:"); sb.Append(sb2); }

        sb.AppendLine();
        sb.AppendLine("Out of scope, with the reason (also in Docs/Build9/ComponentManifest.md):");
        sb.AppendLine("  d10 3D model: no card or rule in the game rolls a d10 yet, and the dice roller has no d10 mesh. DiceService rolls any die as a number.");
        sb.AppendLine($"  GameBox problems: {(box.Validate().Count == 0 ? "none" : string.Join("; ", box.Validate()))}");
        sb.AppendLine();
        sb.AppendLine(missing == 0 ? "EVERY MANIFEST ROW IS IN THE PROJECT" : $"{missing} ROW(S) SHORT");
        sb2.Clear();
        return sb.ToString();
    }

    static readonly StringBuilder sb2 = new StringBuilder();

    static string Where(string row, GameBox box)
    {
        if (row.StartsWith("Board")) return "BoardDefinition Build5/Resources/Board/RepairedFoamBoard.asset, built by TileManager";
        if (row == "Rule sheet") return "RuleBook.cs (R-01..R-43), Rulesheet.cs, PlayerAid asset and HelpPanel prefab (Build 6); setup = SetupProcedure.cs";
        if (row.StartsWith("Hero figures")) return "Player_Fighter, Player_Monk, Player_Wizard, Player_Cleric in GamePlay.unity";
        if (row.StartsWith("Villain figure")) return "Player_Warlock in GamePlay.unity";
        if (row.StartsWith("Minion figures")) return "Minion.prefab, spawned by MinionManager; GameBox.minionFigures";
        if (row.StartsWith("Character stat")) return "BalanceConfig asset: fighter, monk, wizard, cleric, villain rows";
        if (row.Contains("action cards")) return "Card assets (Build6/Resources/Build6/Cards) + card prefabs in the GamePlay hands";
        if (row.StartsWith("Minion card")) return "BalanceConfig.minion + Minion 1 Bite Card asset";
        if (row.StartsWith("Environment cards")) return "GameBox.environmentDeck (drawn in setup step 2.4)";
        if (row.EndsWith("pieces")) return "GameBox.pieces + TerrainType, drawn by TileManager";
        if (row.StartsWith("d"))
        {
            int sides = int.Parse(row.Substring(1));
            var d = box.dice.FirstOrDefault(x => x.sides == sides);
            return d.prefab != null ? $"GameBox.dice + {d.prefab.name}.prefab (DicePrefabs)" : "GameBox.dice; rolled as a number by DiceService (no 3D model: out of scope)";
        }
        return "";
    }
}
