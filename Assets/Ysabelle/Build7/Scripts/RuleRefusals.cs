// literal-audit: presentation only - the refusal banner. Its numbers are layout, colour, timing or ids, not balance (Build 8 audit).
using Convergence.Rules;

// Build 7: how the GamePlay scene refuses a move. Every refusal goes through Show(): it posts the rule id and the
// reason to the message board (GameLog) and shows a banner with the rulesheet section, so a playtester can look the
// rule up. Nothing happens to the game when a move is refused: no points, no action, no dice.
// Sprint 3: the banner is part of the GamePlay screen (GameHud.Refuse) and uses the palette's accent.
public static class RuleRefusals
{
    public static Refusal Last { get; private set; }
    public static int Count { get; private set; }

    const float SecondsOnScreen = 4f;

    // Returns true when the move was refused (r != null), so callers can write: if (RuleRefusals.Show(r)) return;
    public static bool Show(Refusal r)
    {
        if (r == null) return false;
        Last = r;
        Count++;
        GameLog.Action(r.ToString());
        if (GameHud.Instance != null) GameHud.Instance.Refuse(r, SecondsOnScreen);
        return true;
    }

    public static bool Show(string ruleId, string detail) => Show(new Refusal(ruleId, detail));
}
