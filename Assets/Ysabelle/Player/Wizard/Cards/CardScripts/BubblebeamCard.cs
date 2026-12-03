using UnityEngine;
using System.Collections.Generic;

// Bubble Beam: a beam up to the card's range through every character in the line, for the card's dice; full hits are pushed.
// Build 8: range, dice, push squares and cost are on the Bubble Beam Card asset.
public class BubbleBeamCard : ActionCard
{
    public override void InitiateAction(PlayerManager player)
    {
        var spaces = GetSpacesInLines(player.currSpace, Numbers.range, StraightDirections, stopAtCharacters: false);
        player.EnterTargetingMode(spaces, OnTargetChosen, player, "R-21");
    }

    private void OnTargetChosen(Space space, PlayerManager attacker)
    {
        Vector2Int dir = DirectionBetween(attacker.currSpace, space);

        List<Space> beam = GetSpacesInLines(attacker.currSpace, Numbers.range, new[] { dir }, stopAtCharacters: false);
        List<PlayerManager> targets = new List<PlayerManager>();
        for (int i = beam.Count - 1; i >= 0; i--)
        {
            PlayerManager p = FindCharacterOn(beam[i], attacker);
            if (p != null) targets.Add(p);
        }

        if (targets.Count == 0) { Debug.Log("Nobody in the beam's path."); return; }   // free
        if (!TrySpend(attacker)) return;

        int squares = Numbers.pushSquares;
        ResolveAreaAttack(attacker, targets, Numbers.dice,
                          onHit: (target, damage) => PushCharacter(target, dir, squares));
    }
}