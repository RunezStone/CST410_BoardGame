using UnityEngine;

// Build 7: reviving an adjacent ally (rulesheet section 5, "Help a downed ally") is an action every Hero has, not a
// card in a deck. GameManager gives each Hero a ReviveCard at setup. Sprint 3: the button is on the GamePlay screen
// (GameHud), with the player aid's verb. Pressing it with no downed Hero adjacent is refused with R-29.
public static class HelpDownedAllyButton
{
    // Gives a Hero its Revive action if it doesn't have one yet.
    public static ReviveCard GiveTo(PlayerManager hero)
    {
        var card = hero.GetComponent<ReviveCard>();
        if (card != null) return card;
        card = hero.gameObject.AddComponent<ReviveCard>();
        card.cardName = "Revive an Adjacent Ally";
        card.cardDescription = "1 action, 0 points. An adjacent downed Hero rolls d20 + Constitution; 10 or higher stands up with half its max HP.";
        card.points = 0;
        card.costsAction = true;
        return card;
    }
}
