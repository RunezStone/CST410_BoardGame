using UnityEngine;

// Force Blast: a line attack up to the card's range for the card's dice; a full hit pushes the target away.
// Build 8: range, dice, push squares and cost are on the Force Blast Card asset.
public class ForceBlastCard : ActionCard
{
    public override void InitiateAction(PlayerManager player)
    {
        var spaces = GetSpacesInLines(player.currSpace, Numbers.range, StraightDirections);
        player.EnterTargetingMode(spaces, OnTargetChosen, player, "R-21");
    }

    private void OnTargetChosen(Space space, PlayerManager attacker)
    {
        PlayerManager target = FindCharacterOn(space, attacker);
        if (target == null) { Debug.Log("Nobody there to blast."); return; }
        if (!TrySpend(attacker)) return;

        Vector2Int pushDir = DirectionBetween(attacker.currSpace, target.currSpace);
        int squares = Numbers.pushSquares;

        ResolveAttack(attacker, target, Numbers.dice,
                      onHit: () => PushCharacter(target, pushDir, squares));
    }
}