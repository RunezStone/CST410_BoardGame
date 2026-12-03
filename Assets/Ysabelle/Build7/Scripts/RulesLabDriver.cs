// literal-audit: presentation only - the Rules Lab screen. Its numbers are layout, colour, timing or ids, not balance (Build 8 audit).
using System.Collections.Generic;
using System.Linq;
using Convergence.Rules;
using UnityEngine;

// Build 7 Rules Lab (scene: Assets/Ysabelle/Build7/RulesLab.unity, made by Convergence > Build 7 > Create Rules Lab Scene).
// Replays the playtest moments square for square through the rules engine and shows, for each attempted move,
// whether LegalMoves offered it and how TurnStateMachine.Attempt refused it. Also runs the whole rule check.
public class RulesLabDriver : MonoBehaviour
{
    [SerializeField] int fontSize = 16;

    readonly List<string> lines = new List<string>();
    Vector2 scroll;
    GUIStyle mono, button, header;

    void Start()
    {
        Say("CONVERGENCE - BUILD 7 RULES LAB");
        Say("The rulesheet as code: every rule a program can check, with the id posted to the Rules section of the Padlet.");
        Say("");
        foreach (var r in RuleBook.All)
            Say($"  {r.id}  {r.kind,-10}  {r.title}  (section {r.section})");
        Say("");
        Say($"  Left off the list: {RuleBook.Excluded.Count} (see the rule check run for why).");
        Say("");
        Say("Pick a playtest reproduction on the left.");
    }

    void Say(string s)
    {
        foreach (var l in s.Split('\n')) lines.Add(l);
        Debug.Log(s);
    }

    void Run(RuleLab.Playtest p)
    {
        lines.Clear();
        scroll = Vector2.zero;
        Say($"{p.id}: {p.title}");
        Say(p.source);
        Say("");
        p.run(Say);
    }

    void RunAll()
    {
        lines.Clear();
        scroll = Vector2.zero;
        Say(RuleCheckRun.Run(out _, out _));
    }

    void OnGUI()
    {
        if (mono == null)
        {
            mono = new GUIStyle(GUI.skin.label) { fontSize = fontSize, wordWrap = false, richText = false };
            mono.font = Font.CreateDynamicFontFromOSFont("Consolas", fontSize);
            mono.normal.textColor = Color.white;
            button = new GUIStyle(GUI.skin.button) { fontSize = fontSize, wordWrap = true, alignment = TextAnchor.MiddleLeft };
            header = new GUIStyle(GUI.skin.label) { fontSize = fontSize + 4, fontStyle = FontStyle.Bold, normal = { textColor = new Color(1f, 0.85f, 0.4f) } };
        }

        GUI.Box(new Rect(0, 0, Screen.width, Screen.height), GUIContent.none);
        GUILayout.BeginArea(new Rect(12, 12, 300, Screen.height - 24));
        GUILayout.Label("Rules Lab", header);
        foreach (var p in RuleLab.Playtests)
            if (GUILayout.Button($"{p.id}  {p.title}", button, GUILayout.Height(64))) Run(p);
        GUILayout.Space(12);
        if (GUILayout.Button("Run every rule check (R-01 to R-43)", button, GUILayout.Height(52))) RunAll();
        GUILayout.EndArea();

        GUILayout.BeginArea(new Rect(324, 12, Screen.width - 336, Screen.height - 24));
        scroll = GUILayout.BeginScrollView(scroll);
        // IMGUI draws at most ~16k characters per label, so draw in chunks.
        for (int i = 0; i < lines.Count; i += 60)
            GUILayout.Label(string.Join("\n", lines.Skip(i).Take(60)), mono);
        GUILayout.EndScrollView();
        GUILayout.EndArea();
    }
}
