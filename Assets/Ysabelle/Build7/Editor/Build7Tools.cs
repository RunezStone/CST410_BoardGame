using System.IO;
using System.Linq;
using Convergence.Rules;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Menu: Convergence > Build 7 > ...
public static class Build7Tools
{
    const string Folder = "Assets/Ysabelle/Build7";
    const string ScenePath = Folder + "/RulesLab.unity";
    const string ReportPath = "Build7_RuleChecks.txt";
    const string PadletPath = "Docs/Build7/Padlet_Rules_Section.txt";

    // Runs every rule check (both paths for every legality rule) and the playtest reproductions,
    // and writes Build7_RuleChecks.txt at the project root.
    [MenuItem("Convergence/Build 7/Run Rule Checks")]
    public static void RunRuleChecks()
    {
        string report = RuleCheckRun.Run(out int pass, out int fail);
        report = $"Unity {Application.unityVersion}, {System.DateTime.Now:yyyy-MM-dd HH:mm}\n" + report;
        File.WriteAllText(ReportPath, report);
        Debug.Log(report);
        if (fail > 0) Debug.LogError($"Build 7 rule checks: {fail} failed. See {ReportPath}.");
        else Debug.Log($"Build 7 rule checks: all {pass} passed. Written to {ReportPath}.");
    }

    // The text posted to the Rules section of the Index Cards Padlet, one card per rule, straight from RuleBook.
    [MenuItem("Convergence/Build 7/Write Padlet Rules Section Text")]
    public static void WritePadletText()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(PadletPath));
        File.WriteAllText(PadletPath, PadletText());
        Debug.Log($"Wrote {PadletPath}");
    }

    public static string PadletText()
    {
        var sb = new System.Text.StringBuilder();
        foreach (var r in RuleBook.All)
            sb.AppendLine($"{r.id} - {r.title} (section {r.section}, {r.kind})\n{r.text}\n");
        sb.AppendLine("NOT ON THE LIST (depends on something the table has not designed)");
        foreach (var (rule, why) in RuleBook.Excluded) sb.AppendLine($"- {rule}\n  {why}\n");
        return sb.ToString();
    }

    [MenuItem("Convergence/Build 7/Create Rules Lab Scene")]
    public static void CreateScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        var cam = Camera.main;
        if (cam != null)
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.08f, 0.09f, 0.12f);
        }
        new GameObject("Build 7 Rules Lab").AddComponent<RulesLabDriver>();
        EditorSceneManager.SaveScene(scene, ScenePath);
        Debug.Log($"Created {ScenePath}. Press Play.");
    }

    // For command-line use:  Unity -batchmode -projectPath . -executeMethod Build7Tools.Batch -quit
    public static void Batch()
    {
        if (!File.Exists(ScenePath)) CreateScene();
        WritePadletText();
        RunRuleChecks();
    }
}
