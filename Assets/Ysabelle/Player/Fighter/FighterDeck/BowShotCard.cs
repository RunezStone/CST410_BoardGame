using UnityEngine;

// Bow Shot: ranged attack up to the card's range for the card's dice (GDD v4.0 Appendix A).
// Fires up, down, left and right only (a + from the fighter).
// The first character in a line can be shot, but blocks everything behind them.
// Build 8: range, dice and cost are on the Bow Shot Card asset.
public class BowShotCard : ActionCard
{
    public override void InitiateAction(PlayerManager player)
    {
        var spaces = GetSpacesInLines(player.currSpace, Numbers.range, StraightDirections);
        player.EnterTargetingMode(spaces, OnTargetChosen, player, "R-21");
    }

    private void OnTargetChosen(Space space, PlayerManager attacker)
    {
        PlayerManager target = FindCharacterOn(space, attacker);
        if (target == null) { Debug.Log("Nobody there to shoot."); return; }
        if (!TrySpend(attacker)) return;

        ResolveAttack(attacker, target, Numbers.dice);
    }
}
