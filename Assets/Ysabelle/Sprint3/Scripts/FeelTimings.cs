using System.Collections.Generic;
using UnityEngine;

// Sprint 3: how long each moment takes, in seconds, one field per phase, tuned in the Inspector in Play mode
// (an asset keeps what you change in Play mode). Select it with Convergence > Sprint 3 > Select Feel Timings.
[CreateAssetMenu(menuName = "Convergence/Feel Timings", fileName = "FeelTimings")]
public class FeelTimings : ScriptableObject
{
    [System.Serializable]
    public class Moment
    {
        public string name;
        [Tooltip("The exact instant it starts.")] public string startsWhen;
        [Tooltip("What the player sees.")] public string shows;
        [Min(0)] public float before;
        [Min(0)] public float anticipation;
        [Min(0)] public float impact;
        [Min(0)] public float settle;
        [Tooltip("Average times it fires in one game (Docs/Sprint3/MomentFrequency.txt).")] public float timesPerGame;

        public float Total => before + anticipation + impact + settle;
        public float SecondsPerGame => Total * timesPerGame;
        // The class rule: anything that fires more than about thirty times a game lands under 0.25 s.
        public bool WithinBudget => timesPerGame <= 30f || Total < 0.25f;
    }

    public Moment cardPlayed, pointsSpent, hitPointsTick, figureMoved, turnPassed, gameWon;

    public IEnumerable<Moment> All { get { yield return cardPlayed; yield return pointsSpent; yield return hitPointsTick; yield return figureMoved; yield return turnPassed; yield return gameWon; } }

    static FeelTimings current;
    public static FeelTimings Current { get { if (current == null) current = Resources.Load<FeelTimings>("FeelTimings"); return current; } }
}
