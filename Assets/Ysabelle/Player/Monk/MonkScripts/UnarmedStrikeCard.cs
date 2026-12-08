using UnityEngine;

// Unarmed Strike: punch a character on an adjacent square for the card's dice.
// Build 8: dice and cost are on the Unarmed Strike Card asset; "adjacent" is the BalanceConfig reach.
public class UnarmedStrikeCard : ActionCard
{
    [SerializeField] private bool includeDiagonals = true;

    public override void InitiateAction(PlayerManager player)
    {
        player.EnterTargetingMode(GetSpacesInRange(player.currSpace, Reach, includeDiagonals), OnTargetChosen, player, "R-20");
    }

    private void OnTargetChosen(Space space, PlayerManager attacker)
    {
        PlayerManager target = FindCharacterOn(space, attacker);
        if (target == null) { Debug.Log("Nobody there to hit."); return; }   // free: no cost spent
        if (!TrySpend(attacker)) return;

        ResolveAttack(attacker, target, Numbers.dice);
    }
}
