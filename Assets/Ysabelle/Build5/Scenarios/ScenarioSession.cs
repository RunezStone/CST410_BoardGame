using System.Collections.Generic;
using UnityEngine;

// Build 5: carries the scenario chosen on the Scenario Select screen into the GamePlay scene,
// and finds every scenario asset under Resources/Scenarios.
public static class ScenarioSession
{
    public const string ScenarioFolder = "Scenarios";          // Assets/Ysabelle/Build5/Resources/Scenarios
    public const string SelectSceneName = "ScenarioSelect";
    public const string GameSceneName = "GamePlay";

    // Set by the select screen; read by GameManager. Null when GamePlay is played directly from the editor.
    public static ScenarioConfig Selected;

    // This project has "Reload Domain" off in Enter Play Mode Options, so statics survive between Play sessions.
    // Clear the choice at the start of every Play session (the select screen sets it again before GamePlay loads).
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay() => Selected = null;

    // All scenario assets, in teaching order (GDD 5.4).
    public static List<ScenarioConfig> All()
    {
        List<ScenarioConfig> list = new List<ScenarioConfig>(Resources.LoadAll<ScenarioConfig>(ScenarioFolder));
        list.Sort((a, b) => a.teachingOrder != b.teachingOrder
            ? a.teachingOrder.CompareTo(b.teachingOrder)
            : string.CompareOrdinal(a.displayName, b.displayName));
        return list;
    }

    // The chosen scenario, or the first in teaching order if none was chosen.
    public static ScenarioConfig SelectedOrDefault()
    {
        if (Selected != null) return Selected;
        List<ScenarioConfig> all = All();
        return all.Count > 0 ? all[0] : null;
    }
}
