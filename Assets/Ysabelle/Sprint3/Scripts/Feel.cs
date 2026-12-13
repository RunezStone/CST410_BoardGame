using System;
using System.Collections;
using UnityEngine;

public enum FeelPhase { Before, Anticipation, Impact, Settle }

// Plays a moment's four phases in order. draw(phase, t) is called every frame with t going 0..1 inside each phase.
public static class Feel
{
    // The evidence run listens here: called once in the middle of each phase, and holds the moment while a frame is captured.
    public static Action<FeelTimings.Moment, FeelPhase> OnPhase;
    public static bool Hold;

    public static IEnumerator Play(FeelTimings.Moment m, Action<FeelPhase, float> draw, Action done = null)
    {
        float[] seconds = { m.before, m.anticipation, m.impact, m.settle };
        for (int i = 0; i < 4; i++)
        {
            var phase = (FeelPhase)i;
            float t = 0f;
            draw(phase, 0f);
            if (OnPhase != null)
            {
                draw(phase, 0.5f);
                OnPhase(m, phase);
                while (Hold) yield return null;
            }
            while (t < seconds[i])
            {
                yield return null;
                t += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                draw(phase, Mathf.Clamp01(t / seconds[i]));
            }
            draw(phase, 1f);
        }
        done?.Invoke();
    }

    public static float Out(float t) => 1f - (1f - t) * (1f - t);   // fast, then easing to a stop
    public static float In(float t) => t * t;
}
