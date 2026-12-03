using UnityEngine;

// Bite: the minion's only action. Attack roll (the minion's attack bonus, from the BalanceConfig minion stats)
// against one adjacent character for the Bite card's dice. Friendly fire applies like every attack.
// Build 8: dice and cost are on the Bite Card asset; "adjacent" is the BalanceConfig reach.
public class BiteCard : ActionCard
{
    [Tooltip("true = all 8 surrounding squares (Cards.xlsx: Bite is adjacent)")]
    [SerializeField] private bool includeDiagonals = true;

    void Reset() { cardName = "Bite"; }

    public override void InitiateAction(PlayerManager player)
    {
        player.EnterTargetingMode(GetSpacesInRange(player.currSpace, Reach, includeDiagonals), OnTargetChosen, player, "R-20");
    }

    private void OnTargetChosen(Space space, PlayerManager minion)
    {
        PlayerManager target = FindCharacterOn(space, minion);
        if (target == null) { Debug.Log("Nobody there to bite."); return; }   // free
        if (!TrySpend(minion)) return;

        ResolveAttack(minion, target, Numbers.dice);
    }
}
