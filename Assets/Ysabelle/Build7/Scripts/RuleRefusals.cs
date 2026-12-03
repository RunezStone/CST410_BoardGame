// literal-audit: presentation only - the refusal banner. Its numbers are layout, colour, timing or ids, not balance (Build 8 audit).
using Convergence.Rules;
using UnityEngine;

// Build 7: how the GamePlay scene refuses a move. Every refusal goes through Show(): it posts the
// rule id and the reason to the message board (GameLog) and draws a banner across the top of the
// screen with the rulesheet section, so a playtester can look the rule up.
// Nothing happens to the game when a move is refused: no points, no action, no dice.
public class RuleRefusals : MonoBehaviour
{
    static RuleRefusals instance;

    public static Refusal Last { get; private set; }
    public static int Count { get; private set; }

    [SerializeField] float secondsOnScreen = 4f;

    Refusal current;
    float shownAt;
    GUIStyle box, title, body;

    // Returns true when the move was refused (r != null), so callers can write: if (RuleRefusals.Show(r)) return;
    public static bool Show(Refusal r)
    {
        if (r == null) return false;
        Last = r;
        Count++;
        GameLog.Action(r.ToString());
        if (!Application.isPlaying) return true;
        if (instance == null) instance = new GameObject("Rule Refusals (Build 7)").AddComponent<RuleRefusals>();
        instance.current = r;
        instance.shownAt = Time.unscaledTime;
        return true;
    }

    public static bool Show(string ruleId, string detail) => Show(new Refusal(ruleId, detail));

    void OnGUI()
    {
        if (current == null || Time.unscaledTime - shownAt > secondsOnScreen) return;

        if (box == null)
        {
            var bg = new Texture2D(1, 1);
            bg.SetPixel(0, 0, new Color(0.55f, 0.08f, 0.08f, 0.92f));
            bg.Apply();
            box = new GUIStyle(GUI.skin.box) { normal = { background = bg } };
            title = new GUIStyle(GUI.skin.label) { fontSize = 26, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } };
            body = new GUIStyle(GUI.skin.label) { fontSize = 19, wordWrap = true, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } };
        }

        float w = Mathf.Min(980f, Screen.width - 40f);
        var rect = new Rect((Screen.width - w) / 2f, 18f, w, 128f);
        GUI.Box(rect, GUIContent.none, box);
        var rule = current.Rule;
        GUI.Label(new Rect(rect.x, rect.y + 8, w, 34), $"REFUSED  {current.ruleId}  {rule?.title}", title);
        GUI.Label(new Rect(rect.x + 16, rect.y + 44, w - 32, 50), current.detail, body);
        GUI.Label(new Rect(rect.x + 16, rect.y + 94, w - 32, 28), $"Rulesheet section {rule?.section}", body);
    }
}
