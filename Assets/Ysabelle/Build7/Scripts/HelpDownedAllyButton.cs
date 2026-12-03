// literal-audit: presentation only - an on-screen button. Its numbers are layout, colour, timing or ids, not balance (Build 8 audit).
using UnityEngine;

// Build 7: "Help a downed ally" (rulesheet section 5) is an action every Hero has, not a card in a deck.
// ReviveCard had the rule in it since Build 3 but was never attached to anyone, so in GamePlay nobody could
// help. GameManager now gives each Hero a ReviveCard at setup, and this button plays it for the Hero whose
// turn it is. The button is always there on a Hero's turn: pressing it when no downed Hero is adjacent is a
// direct attempt, and it is refused with R-29 like any other illegal move.
public class HelpDownedAllyButton : MonoBehaviour
{
    GameManager gm;
    GUIStyle style;

    public static void Ensure(GameManager gm)
    {
        if (FindAnyObjectByType<HelpDownedAllyButton>() != null) return;
        var b = new GameObject("Help a Downed Ally button (Build 7)").AddComponent<HelpDownedAllyButton>();
        b.gm = gm;
    }

    // Gives a Hero its Help action if it doesn't have one yet.
    public static ReviveCard GiveTo(PlayerManager hero)
    {
        var card = hero.GetComponent<ReviveCard>();
        if (card != null) return card;
        card = hero.gameObject.AddComponent<ReviveCard>();
        card.cardName = "Help a Downed Ally";
        card.cardDescription = "1 action, 0 points. An adjacent downed Hero rolls d20 + Constitution; 10 or higher stands up with half its max HP.";
        card.points = 0;
        card.costsAction = true;
        return card;
    }

    void OnGUI()
    {
        if (gm == null || !gm.GameReady || gm.IsOver) return;
        PlayerManager p = gm.CurrentPlayer;
        if (p == null || p.isMinion || p.team != Team.HERO || !p.IsTurn) return;

        style ??= new GUIStyle(GUI.skin.button) { fontSize = 18, fontStyle = FontStyle.Bold };
        var rect = new Rect(20f, Screen.height * 0.42f, 290f, 46f);
        if (GUI.Button(rect, "Help a downed ally (R-29)", style))
            GiveTo(p).Play(p);
    }
}
