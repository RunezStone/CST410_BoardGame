using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Build 5 editor menu: Convergence > Build 5 > ...
public static class Build5Tools
{
    const string SelectScenePath = "Assets/Ysabelle/Build5/ScenarioSelect.unity";
    const string StartScenePath = "Assets/Jacob/Start Screen.unity";
    const string GameScenePath = "Assets/Ysabelle/GamePlay.unity";

    // Makes the ScenarioSelect scene (a camera and one ScenarioSelectMenu) and puts the scenes in build order:
    // Start Screen -> ScenarioSelect -> GamePlay.
    [MenuItem("Convergence/Build 5/Create Scenario Select Scene")]
    public static void CreateSelectScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        Camera cam = Object.FindAnyObjectByType<Camera>();
        if (cam != null) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.1f, 0.12f, 0.16f); }
        new GameObject("Scenario Select").AddComponent<ScenarioSelectMenu>();
        EditorSceneManager.SaveScene(scene, SelectScenePath);
        SetBuildScenes();
        Debug.Log("Created " + SelectScenePath);
    }

    [MenuItem("Convergence/Build 5/Set Build Scene Order")]
    public static void SetBuildScenes()
    {
        var wanted = new List<string> { StartScenePath, SelectScenePath, GameScenePath };
        var scenes = wanted.Select(p => new EditorBuildSettingsScene(p, true)).ToList();
        foreach (var s in EditorBuildSettings.scenes)
            if (!wanted.Contains(s.path)) scenes.Add(s);
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    [MenuItem("Convergence/Build 5/Validate Scenario Assets")]
    public static void Validate()
    {
        foreach (ScenarioConfig s in ScenarioSession.All())
        {
            var problems = s.Validate();
            Debug.Log($"{s.teachingOrder}. {s.displayName}: {s.tiles.Count} tiles, {s.OpenSquareCount()} open, " +
                      $"{s.VictoryText()}, {s.RoundLimitText()} -> " + (problems.Count == 0 ? "OK" : string.Join("; ", problems)));
        }
    }

    // Plays GamePlay once per scenario and writes Build5_SmokeRun.txt (see ScenarioSmokeRunner).
    [MenuItem("Convergence/Build 5/Smoke Run All Scenarios")]
    public static void SmokeRun()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorSceneManager.OpenScene(SelectScenePath);
        ScenarioSmokeRunner.Requested = true;
        EditorApplication.isPlaying = true;
    }

    // Batch mode: Unity.exe -batchmode -projectPath . -executeMethod Build5Tools.BatchSmokeRun
    public static void BatchSmokeRun()
    {
        if (!System.IO.File.Exists(SelectScenePath)) CreateSelectScene();
        ScenarioSmokeRunner.QuitEditorWhenDone = true;
        SmokeRun();
    }
}
