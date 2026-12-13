using UnityEditor;
using UnityEngine;

// Sprint 3: drives the evidence run (Sprint3EvidenceRunner) from the menu or the command line.
//   Unity.exe -projectPath . -executeMethod Sprint3Capture.Batch    (needs the editor window: it captures the Game view)
public static class Sprint3Capture
{
    [MenuItem("Convergence/Sprint 3/Run Evidence (captures + checks)")]
    public static void Run() => Begin(false);

    public static void Batch() => Begin(true);

    public static void BatchSmall()
    {
        SessionState.SetBool(Sprint3EvidenceRunner.SmallKey, true);
        Begin(true, 1280, 720);
    }

    static void Begin(bool quit, uint w = 1920, uint h = 1080)
    {
        PlayModeWindow.SetViewType(PlayModeWindow.PlayModeViewTypes.GameView);
        PlayModeWindow.SetCustomRenderingResolution(w, h, "Sprint 3 evidence");
        SessionState.SetBool(Sprint3EvidenceRunner.RequestKey, true);
        SessionState.SetBool(Sprint3EvidenceRunner.QuitKey, quit);
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Jacob/Start Screen.unity");
        EditorApplication.isPlaying = true;
    }
}
